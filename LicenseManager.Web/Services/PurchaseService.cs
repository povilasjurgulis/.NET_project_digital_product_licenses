using LicenseManager.Web.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class PurchaseService : IPurchaseService
{
    private readonly AppDbContext _context;

    private const int InitialDownloadLimit = 3;

    public PurchaseService(AppDbContext context)
    {
        _context = context;
    }

    public Task<CheckoutViewModel?> GetCheckoutAsync(int productId)
    {
        return _context.Products
            .AsNoTracking()
            .Where(product => product.Id == productId)
            .Select(product => new CheckoutViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Price = product.Price
            })
            .SingleOrDefaultAsync();
    }

    public async Task<int?> CreateOrderAsync(
        string clientId,
        int productId)
    {
        CheckClientId(clientId);

        Product? product = await _context.Products
            .AsNoTracking()
            .SingleOrDefaultAsync(product => product.Id == productId);

        if (product is null)
        {
            return null;
        }

        // Kainą paimame iš duomenų bazės.
        Order order = new Order(clientId);

        order.AddItem(
            new OrderItem(product.Id, product.Price));

        _context.Orders.Add(order);

        await _context.SaveChangesAsync();

        return order.OrderId;
    }

    public async Task<OrderDetailsViewModel?> GetOrderAsync(
        string clientId,
        int orderId)
    {
        CheckClientId(clientId);

        Order? order = await _context.Orders
            .AsNoTracking()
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
            OrderId = order.OrderId,
            CreatedAtUtc = order.OrderCreationDate,
            PaymentStatus = order.PaymentStatus,

            Items = order.Items
                .Select(item => new OrderLineViewModel
                {
                    ProductName = item.Product.Name,
                    Price = item.PriceAtTheTime,
                    LicenseKey = keys.GetValueOrDefault(item.OrderItemId)
                })
                .ToList()
        };
    }

    public async Task<PurchaseOutcome> PayAsync(
        string clientId,
        int orderId)
    {
        CheckClientId(clientId);

        Order? order = await _context.Orders
            .Include(order => order.Items)
            .SingleOrDefaultAsync(order =>
                order.OrderId == orderId &&
                order.ClientId == clientId);

        if (order is null)
        {
            return PurchaseOutcome.NotFound;
        }

        if (order.PaymentStatus == OrderPaymentStatus.Paid)
        {
            return PurchaseOutcome.AlreadyPaid;
        }

        if (order.PaymentStatus == OrderPaymentStatus.Cancelled)
        {
            return PurchaseOutcome.AlreadyCancelled;
        }

        if (order.Items.Count == 0)
        {
            return PurchaseOutcome.InvalidState;
        }

        order.MarkAsPaid();

        foreach (OrderItem item in order.Items)
        {
            License license = new License(
                item,
                InitialDownloadLimit);

            _context.Licenses.Add(license);
        }

        // Užsakymo būsena ir licencijos išsaugomos kartu.
        return await SaveActionAsync(
            clientId,
            orderId,
            PurchaseOutcome.Paid);
    }

    public async Task<PurchaseOutcome> CancelAsync(
        string clientId,
        int orderId)
    {
        CheckClientId(clientId);

        Order? order = await _context.Orders
            .SingleOrDefaultAsync(order =>
                order.OrderId == orderId &&
                order.ClientId == clientId);

        if (order is null)
        {
            return PurchaseOutcome.NotFound;
        }

        if (order.PaymentStatus == OrderPaymentStatus.Paid)
        {
            return PurchaseOutcome.AlreadyPaid;
        }

        if (order.PaymentStatus == OrderPaymentStatus.Cancelled)
        {
            return PurchaseOutcome.AlreadyCancelled;
        }

        order.Cancel();

        return await SaveActionAsync(
            clientId,
            orderId,
            PurchaseOutcome.Cancelled);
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
                PaymentStatus = order.PaymentStatus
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
                OrderId = license.OrderItem.OrderId,
                ProductName = license.OrderItem.Product.Name,
                LicenseKey = license.LicenseKey,
                IsActive = license.IsActive,
                DownloadCount = license.DownloadCount,
                DownloadLimit = license.DownloadLimit
            });

    private async Task<PurchaseOutcome> SaveActionAsync(
        string clientId,
        int orderId,
        PurchaseOutcome success)
    {
        try
        {
            await _context.SaveChangesAsync();

            return success;
        }
        catch (DbUpdateConcurrencyException)
        {
            return await ReadCurrentOutcomeAsync(clientId, orderId);
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is SqliteException sqlite &&
            sqlite.SqliteExtendedErrorCode == 2067)
        {
            return await ReadCurrentOutcomeAsync(clientId, orderId);
        }
        catch (Exception exception) when (
            exception is SqliteException { SqliteErrorCode: 5 or 6 } ||
            exception is DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 5 or 6 } })
        {
            // SQLite laukimas ribotas connection timeout; nepavykus vartotojas gali kartoti POST.
            _context.ChangeTracker.Clear();
            return PurchaseOutcome.Retry;
        }
    }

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
                "Nenurodytas kliento ID.",
                nameof(clientId));
        }
    }
}
