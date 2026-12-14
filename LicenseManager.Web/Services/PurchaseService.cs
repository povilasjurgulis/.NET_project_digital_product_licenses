using LicenseManager.Web.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class PurchaseService : IPurchaseService
{
    private readonly AppDbContext _context;
    private readonly TimeProvider _clock;
    private readonly CurrencyCatalog _currencies;

    public PurchaseService(AppDbContext context, TimeProvider? clock = null, CurrencyCatalog? currencies = null)
    {
        _context = context;
        _currencies = currencies ?? CurrencyCatalog.Default;
        _clock = clock ?? TimeProvider.System;
    }

    // Compatibility for existing EUR callers; all availability/pricing rules stay in PricingService.
    public async Task<CheckoutViewModel?> GetCheckoutAsync(int productId)
    {
        try
        {
            var quote=await new PricingService(_context,_clock,_currencies).QuoteAsync("",productId,"EUR");
            var line=quote.Lines.Single();
            return new(){ProductId=line.Product.Id,ProductName=line.Product.Name,Price=line.Price};
        }
        catch(BusinessException){return null;}
    }

    public Task<int?> CreateOrderAsync(string clientId, int productId) => CreateCheckoutAsync(clientId, Guid.NewGuid().ToString("N"), productId);

    public async Task<int?> CreateCheckoutAsync(string clientId, string key, int? productId = null, string? currency = null, string? expectedFingerprint = null)
    {
        CheckClientId(clientId);
        if (!Guid.TryParseExact(key, "N", out _)) throw new BusinessException("Refresh checkout and try again.");
        await using var tx = await _context.Database.BeginTransactionAsync();
        if (!await new AccountAccess(_context, _clock).IsActiveAsync(clientId)) throw new BusinessException("Your account is unavailable.");
        var existing = await _context.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.ClientId == clientId && x.CheckoutKey == key);
        if (existing is not null)
        {
            if (existing.Origin != OrderOrigin.Purchase) throw new BusinessException("This checkout identifier belongs to another order type. Review checkout again.");
            return existing.OrderId;
        }
        await _currencies.RevalidateQuoteAsync();
        PriceQuote quote;
        try { quote = await new PricingService(_context, _clock, _currencies).QuoteAsync(clientId, productId, productId.HasValue ? currency : null); }
        catch (BusinessException) when (productId.HasValue && expectedFingerprint is null) { return null; }
        if(expectedFingerprint is not null && expectedFingerprint != quote.Fingerprint) throw new BusinessException("Prices or license terms changed. Review the updated total and confirm again.");
        var order = new Order(clientId) { Currency = quote.Currency, CheckoutKey = key, Discount = quote.Discount, CouponCode = quote.CouponCode, CouponSnapshot = quote.CouponSnapshot };
        foreach (var line in quote.Lines)
        {
            var item = new OrderItem(line.Product.Id, line.Price) { PriceProvenance=line.PriceProvenance, CartItemId = line.CartItemId, BundleCartItemId=line.Bundle?.CartId, BundleIdSnapshot=line.Bundle?.BundleId, BundleNameSnapshot=line.Bundle?.Name, BundleTotalMinorSnapshot=line.Bundle?.TotalMinor };
            item.Snapshot(line.Product); order.AddItem(item);
        }
        _context.Orders.Add(order);
        await _context.SaveChangesAsync(); await tx.CommitAsync(); return order.OrderId;
    }

    public async Task<OrderDetailsViewModel?> GetOrderAsync(
        string clientId,
        int orderId)
    {
        CheckClientId(clientId);

        Order? order = await _context.Orders
            .AsNoTracking().Include(x => x.Renewal)
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
            .SingleOrDefaultAsync(order =>
                order.OrderId == orderId &&
                order.ClientId == clientId);

        if (order is null)
        {
            return null;
        }

        var keys = await _context.Licenses
            .AsNoTracking()
            .Where(license =>
                license.OrderItem.OrderId == orderId &&
                license.OrderItem.Order.ClientId == clientId)
            .ToDictionaryAsync(
                license => license.OrderItemId,
                license => license.LicenseKey);

        return new OrderDetailsViewModel
        {
            Renewal = order.Renewal, OrderId = order.OrderId,
            CreatedAtUtc = order.OrderCreationDate,
            Origin = order.Origin,
            PaymentStatus = order.PaymentStatus,
            Discount = order.Discount, CouponCode = order.CouponCode, Currency = order.Currency,

            Items = order.Items
                .Select(item => new OrderLineViewModel
                {
                    ProductName = string.IsNullOrEmpty(item.ProductName) ? item.Product.Name : item.ProductName,
                    Price = item.PriceAtTheTime,
                    BundleName = item.BundleNameSnapshot, PlanName = item.PlanName, DownloadLimit = item.DownloadLimit, ValidityDays = item.ValidityDays,
                    LicenseKey = keys.GetValueOrDefault(item.OrderItemId)
                })
                .ToList()
        };
    }

    public Task<PurchaseOutcome> PayAsync(string clientId, int orderId) => ChangeStateAsync(clientId, orderId, true);
    public Task<PurchaseOutcome> CancelAsync(string clientId, int orderId) => ChangeStateAsync(clientId, orderId, false);

    private async Task<PurchaseOutcome> ChangeStateAsync(string clientId, int orderId, bool pay)
    {
        CheckClientId(clientId);
        _context.ChangeTracker.Clear(); // Read current DB state, including in reused contexts.
        try
        {
            // SQLite immediate write transaction serializes coupon limits, payment and cancellation.
            await using var tx = await _context.Database.BeginTransactionAsync();
            if (!await new AccountAccess(_context, _clock).IsActiveAsync(clientId)) return PurchaseOutcome.AccountUnavailable;
            var order = await _context.Orders.Include(x => x.Items).ThenInclude(x => x.Product.Category)
                .Include(x => x.Items).ThenInclude(x => x.Product.DefaultLicensePlan)
                .SingleOrDefaultAsync(x => x.OrderId == orderId && x.ClientId == clientId);
            if (order is null) return PurchaseOutcome.NotFound;
            if (order.PaymentStatus == OrderPaymentStatus.Paid) return PurchaseOutcome.AlreadyPaid;
            if (order.PaymentStatus == OrderPaymentStatus.Cancelled) return PurchaseOutcome.AlreadyCancelled;
            if (pay && order.Origin == OrderOrigin.Renewal) return PurchaseOutcome.InvalidState;
            if (pay)
            {
                if (order.Items.Count == 0 || order.Items.Any(x => x.Product.IsArchived || x.Product.Category.IsArchived || x.Product.DefaultLicensePlan.IsArchived))
                    return PurchaseOutcome.InvalidState;
                await new CouponService(_context, _clock,_currencies).ConsumeAsync(clientId, order);
                order.MarkAsPaid();
                await new NotificationService(_context, _clock).QueueAsync(clientId, $"payment:{orderId}", "Your purchase is ready", "Open My Library to download your products.", $"/Orders/Details/{orderId}");
                foreach (var item in order.Items) _context.Licenses.Add(new License(item, _clock.GetUtcNow().UtcDateTime));
                var cartIds = order.Items.Where(x => x.CartItemId.HasValue).Select(x => x.CartItemId!.Value).ToArray();
                _context.CartItems.RemoveRange(await _context.CartItems.Where(x => x.ClientId == clientId && cartIds.Contains(x.Id)).ToListAsync());
                var bundleCartIds=order.Items.Where(x=>x.BundleCartItemId.HasValue).Select(x=>x.BundleCartItemId!.Value).Distinct().ToArray();
                _context.RemoveRange(await _context.Set<BundleCartItem>().Where(x=>x.ClientId==clientId && bundleCartIds.Contains(x.Id)).ToListAsync());
                if ((cartIds.Length > 0 || bundleCartIds.Length>0) && !await _context.CartItems.AnyAsync(x => x.ClientId == clientId && !cartIds.Contains(x.Id)) && !await _context.Set<BundleCartItem>().AnyAsync(x=>x.ClientId==clientId && !bundleCartIds.Contains(x.Id)))
                {
                    var state = await _context.CartStates.FindAsync(clientId);
                    if (state?.CouponCode == order.CouponCode && state is not null) state.CouponCode = null;
                }
            }
            else order.Cancel();
            await _context.SaveChangesAsync(); await tx.CommitAsync();
            return pay ? PurchaseOutcome.Paid : PurchaseOutcome.Cancelled;
        }
        catch (BusinessException) { _context.ChangeTracker.Clear(); return PurchaseOutcome.CouponUnavailable; }
        catch (DbUpdateConcurrencyException) { return await ReadCurrentOutcomeAsync(clientId, orderId); }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        { return await ReadCurrentOutcomeAsync(clientId, orderId); }
        catch (Exception ex) when (ex is SqliteException { SqliteErrorCode: 5 or 6 } || ex is DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 5 or 6 } })
        { _context.ChangeTracker.Clear(); return PurchaseOutcome.Retry; }
    }

    public async Task<LicenseListViewModel> GetLicensesAsync(
        string clientId, string? search, bool? isActive, int page)
    {
        CheckClientId(clientId);

        var query = OwnedLicenses(clientId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(license => license.OrderItem.Product.Name.Contains(search));
        if (isActive.HasValue)
            query = query.Where(license => license.IsActive == isActive.Value);

        var items = await ProjectLicenses(query)
            .Skip((page - 1) * 20).Take(21).ToListAsync();
        return new LicenseListViewModel
        {
            Items = items.Take(20).ToList(), Page = page, HasNext = items.Count > 20,
            Search = search, IsActive = isActive
        };
    }

    public Task<MyLicenseViewModel?> GetLicenseAsync(string clientId, int licenseId)
    {
        CheckClientId(clientId);
        return ProjectLicenses(OwnedLicenses(clientId))
            .SingleOrDefaultAsync(license => license.LicenseId == licenseId);
    }

    public async Task<OrderListViewModel> GetOrdersAsync(
        string clientId, OrderPaymentStatus? status, int page)
    {
        CheckClientId(clientId);
        var query = _context.Orders.AsNoTracking().Where(order => order.ClientId == clientId);
        if (status.HasValue)
            query = query.Where(order => order.PaymentStatus == status.Value);
        var items = await query.OrderByDescending(order => order.OrderId)
            .Skip((page - 1) * 20).Take(21)
            .Select(order => new OrderSummaryViewModel
            {
                OrderId = order.OrderId, CreatedAtUtc = order.OrderCreationDate,
                PaymentStatus = order.PaymentStatus, Origin = order.Origin
            }).ToListAsync();
        return new OrderListViewModel
        {
            Items = items.Take(20).ToList(), Page = page, HasNext = items.Count > 20, Status = status
        };
    }

    private IQueryable<License> OwnedLicenses(string clientId) =>
        _context.Licenses
            .AsNoTracking()
            .Where(license =>
                license.OrderItem.Order.ClientId == clientId &&
                license.OrderItem.Order.PaymentStatus
                    == OrderPaymentStatus.Paid);

    private static IQueryable<MyLicenseViewModel> ProjectLicenses(IQueryable<License> query) =>
        query
            .OrderByDescending(license => license.LicenseId)
            .Select(license => new MyLicenseViewModel
            {
                LicenseId = license.LicenseId,
                ProductId = license.ProductId,
                CoverPath = license.OrderItem.Product.CoverPath,
                Origin = license.OrderItem.Order.Origin,
                OrderId = license.OrderItem.OrderId,
                ProductName = license.OrderItem.Product.Name,
                LicenseKey = license.LicenseKey,
                IsActive = license.IsActive,
                DownloadCount = license.DownloadCount,
                DownloadLimit = license.DownloadLimit,
                ExpiresAtUtc = license.ExpiresAtUtc, PlanName = license.PlanName
            });

    private async Task<PurchaseOutcome> ReadCurrentOutcomeAsync(
        string clientId,
        int orderId)
    {
        // Po konflikto pašaliname pasenusius objektus.
        _context.ChangeTracker.Clear();

        Order? order = await _context.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(order =>
                order.OrderId == orderId &&
                order.ClientId == clientId);

        if (order is null)
        {
            return PurchaseOutcome.NotFound;
        }

        return order.PaymentStatus switch
        {
            OrderPaymentStatus.Paid => PurchaseOutcome.AlreadyPaid,
            OrderPaymentStatus.Cancelled => PurchaseOutcome.AlreadyCancelled,
            _ => PurchaseOutcome.Retry
        };
    }

    private static void CheckClientId(string clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new ArgumentException(
                "A customer ID is required.",
                nameof(clientId));
        }
    }
}
