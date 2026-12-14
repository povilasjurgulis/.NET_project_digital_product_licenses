using System.Security.Cryptography;
using System.Text.Json;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace LicenseManager.Web.Services;

public record AcceptedRenewal(string Owner, int LicenseId, int OfferId, string Currency, string CheckoutKey, string Fingerprint, DateTime UntilUtc);
public class RenewalService(AppDbContext db, CurrencyCatalog currencies, AccountAccess accounts, AuditService audit,
    NotificationService notifications, TimeProvider clock, IDataProtectionProvider protection)
{
    private readonly IDataProtector review = protection.CreateProtector("CreatorVault.RenewalReview.v1");
    private IQueryable<License> Owned(string owner) => db.Licenses.Include(x => x.OrderItem.Order).Include(x => x.OrderItem.Product)
        .Where(x => x.OrderItem.Order.ClientId == owner && x.OrderItem.Order.PaymentStatus == OrderPaymentStatus.Paid);
    public Task<License?> LicenseAsync(string owner, int id) => Owned(owner).AsNoTracking().SingleOrDefaultAsync(x => x.LicenseId == id);
    public async Task<RenewalOffersPage> OffersAsync(string owner, int licenseId, string currency, SearchQuery query)
    {
        await currencies.LoadAsync();
        var license = await LicenseAsync(owner, licenseId) ?? throw new BusinessException("License unavailable.");
        if (!await accounts.IsActiveAsync(owner) || !license.IsActive) return new([],query,false,licenseId,currency,"Suspended or unavailable licenses cannot be renewed.");
        if (license.OrderItem.LicensePlanIdSnapshot is null)
            return new([],query,false,licenseId,currency,"The original plan for this older license cannot be identified safely. Contact support.");
        var rows = db.Set<RenewalOffer>().AsNoTracking().Include(x => x.Prices)
            .Where(x => !x.IsArchived && x.LicensePlanId == license.OrderItem.LicensePlanIdSnapshot && x.Prices.Any(p=>p.Currency==currency));
        if (!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>x.Name.Contains(query.Q));
        var offers=await rows.OrderBy(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        var result = new List<RenewalPreview>();string? unavailableReason=null;
        foreach (var offer in offers.Take(query.PageSize))
        {
            if (!offer.Prices.Any(x => x.Currency == currency)) continue;
            try { result.Add(Preview(license, offer, currency)); }
            catch (BusinessException ex) { unavailableReason??=ex.Message; }
        }
        return new(result,query,offers.Count>query.PageSize,licenseId,currency,result.Count==0?unavailableReason:null);
    }
    public async Task<RenewalPreview> QuoteAsync(string owner, int licenseId, int offerId, string currency)
    {
        if (!await accounts.IsActiveAsync(owner)) throw new BusinessException("Your account is unavailable.");
        await currencies.LoadAsync();
        var license = await LicenseAsync(owner, licenseId) ?? throw new BusinessException("License unavailable.");
        var offer = await db.Set<RenewalOffer>().AsNoTracking().Include(x => x.Prices)
            .SingleOrDefaultAsync(x => x.Id == offerId && !x.IsArchived) ?? throw new BusinessException("Renewal offer unavailable.");
        if (license.OrderItem.LicensePlanIdSnapshot != offer.LicensePlanId) throw new BusinessException("This offer does not apply to your license plan.");
        return Preview(license, offer, currency);
    }
    private RenewalPreview Preview(License license, RenewalOffer offer, string currency)
    {
        currencies.Validate(currency);
        var resolved=currencies.Resolve(offer.Prices,currency);
        long amount = resolved.AmountMinor ?? throw new BusinessException($"This offer is unavailable in {currency}. {resolved.Reason}");
        var result = Calculate(license, offer.AdditionalDays, offer.AdditionalDownloads, clock.GetUtcNow().UtcDateTime);
        string fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {
            license.LicenseId, LicenseRevision=license.Revision, offer.Id, OfferRevision=offer.Revision, offer.Name, offer.AdditionalDays, offer.AdditionalDownloads, currency, amount
        })));
        return new(license, offer, currency, amount, result.Expiry, result.Limit, fingerprint,resolved.Provenance);
    }
    public static (DateTime? Expiry, int Limit) Calculate(License license, int days, int allowance, DateTime now)
    {
        if (!license.IsActive) throw new BusinessException("Suspended licenses cannot be renewed.");
        if (days < 0 || allowance < 0 || days > 3650 || allowance > 100000 || days + allowance == 0)
            throw new BusinessException("This offer has invalid benefit terms.");
        if (license.ExpiresAtUtc is null && allowance == 0) throw new BusinessException("A perpetual license requires an offer with additional download allowance.");
        DateTime? expiry = license.ExpiresAtUtc;
        try
        {
            if (expiry.HasValue && days > 0) expiry = (expiry.Value > now ? expiry.Value : now).AddDays(days);
        }
        catch (ArgumentOutOfRangeException) { throw new BusinessException("The resulting expiry is outside the supported date range."); }
        long limit = (long)license.DownloadLimit + allowance;
        if (limit > 1000000) throw new BusinessException("The resulting allowance exceeds 1,000,000 download attempts.");
        if (license.ExpiresAtUtc <= now && (expiry <= now || limit <= license.DownloadCount))
            throw new BusinessException("An expired license needs an offer that restores both valid time and available downloads.");
        return (expiry, (int)limit);
    }
    public string ReviewToken(string owner, RenewalPreview preview) => review.Protect(JsonSerializer.Serialize(new AcceptedRenewal(
        owner, preview.License.LicenseId, preview.Offer.Id, preview.Currency, Guid.NewGuid().ToString("N"), preview.Fingerprint, clock.GetUtcNow().UtcDateTime.AddMinutes(30))));
    private AcceptedRenewal Read(string owner, int license, string token)
    {
        try
        {
            var accepted = JsonSerializer.Deserialize<AcceptedRenewal>(review.Unprotect(token));
            if (accepted is null || accepted.Owner != owner || accepted.LicenseId != license || accepted.UntilUtc <= clock.GetUtcNow().UtcDateTime)
                throw new CryptographicException();
            return accepted;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or ArgumentException)
        { throw new BusinessException("Review the current renewal terms and price before creating an order."); }
    }
    public async Task<int> CreateAsync(string owner, int licenseId, string token)
    {
        var accepted = Read(owner, licenseId, token);
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await accounts.IsActiveAsync(owner)) throw new BusinessException("Your account is unavailable.");
        var existing = await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.ClientId == owner && x.CheckoutKey == accepted.CheckoutKey);
        if (existing is not null)
        {
            if (existing.Origin != OrderOrigin.Renewal || !await db.Set<RenewalPurchase>().AnyAsync(x => x.OrderId == existing.OrderId && x.LicenseId == licenseId))
                throw new BusinessException("This checkout identifier belongs to a different order. Review the renewal again.");
            return existing.OrderId;
        }
        await currencies.RevalidateQuoteAsync();
        var quote = await QuoteAsync(owner, licenseId, accepted.OfferId, accepted.Currency);
        if (quote.Fingerprint != accepted.Fingerprint) throw new BusinessException("The license, offer or price changed. Review the current terms and confirm again.");
        var order = new Order(owner, OrderOrigin.Renewal) { Currency = quote.Currency, CheckoutKey = accepted.CheckoutKey };
        order.Renewal = new RenewalPurchase {
            PriceProvenance=quote.PriceProvenance, LicenseId = licenseId, OfferId = quote.Offer.Id, OfferName = quote.Offer.Name, OfferRevision = quote.Offer.Revision,
            ProductName = quote.License.OrderItem.ProductName, AmountMinor = quote.AmountMinor,
            AdditionalDays = quote.Offer.AdditionalDays, AdditionalDownloads = quote.Offer.AdditionalDownloads
        };
        db.Add(order); await db.SaveChangesAsync(); await tx.CommitAsync(); return order.OrderId;
    }
    public async Task<PurchaseOutcome> PayAsync(string owner, int orderId)
    {
        try { return await PayOnceAsync(owner, orderId); }
        catch (Exception ex) when (ex is SqliteException { SqliteErrorCode: 5 or 6 } || ex is DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 5 or 6 } })
        {
            db.ChangeTracker.Clear();
            return PurchaseOutcome.Retry;
        }
    }
    private async Task<PurchaseOutcome> PayOnceAsync(string owner, int orderId)
    {
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await accounts.IsActiveAsync(owner)) throw new BusinessException("Your account is unavailable.");
        var order = await db.Orders.Include(x => x.Renewal).SingleOrDefaultAsync(x => x.OrderId == orderId && x.ClientId == owner && x.Origin == OrderOrigin.Renewal);
        if (order is null) return PurchaseOutcome.NotFound;
        if (order.PaymentStatus == OrderPaymentStatus.Paid) return PurchaseOutcome.AlreadyPaid;
        if (order.PaymentStatus == OrderPaymentStatus.Cancelled) return PurchaseOutcome.AlreadyCancelled;
        var purchase = order.Renewal ?? throw new BusinessException("Renewal terms are unavailable.");
        var license = await Owned(owner).SingleOrDefaultAsync(x => x.LicenseId == purchase.LicenseId) ?? throw new BusinessException("License unavailable.");
        DateTime now = clock.GetUtcNow().UtcDateTime;
        var result = Calculate(license, purchase.AdditionalDays, purchase.AdditionalDownloads, now);
        var history = new RenewalHistory {
            OrderId = orderId, LicenseId = license.LicenseId, AppliedAtUtc = now,
            PreviousExpiryUtc = license.ExpiresAtUtc, ResultingExpiryUtc = result.Expiry,
            PreviousLimit = license.DownloadLimit, ResultingLimit = result.Limit
        };
        license.ChangeDownloadLimit(result.Limit);
        license.ChangeExpiry(result.Expiry);
        order.MarkAsPaid(); db.Add(history);
        await ExpiryReminderService.SupersedeAsync(db, license.LicenseId, license.ExpiryVersion, now);
        audit.Record("License.Renewed", "License", license.LicenseId.ToString(), "License renewal purchase",
            $"Limit={history.PreviousLimit}; Expiry={history.PreviousExpiryUtc:O}",
            $"Order={orderId}; Limit={result.Limit}; Expiry={result.Expiry:O}; AmountMinor={purchase.AmountMinor}; Currency={order.Currency}", systemActor: owner);
        await notifications.QueueAsync(owner, $"renewal:{orderId}", "License renewed", $"{purchase.ProductName}: your license benefits are ready.", $"/Licenses/Details/{license.LicenseId}");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return PurchaseOutcome.Paid;
    }
    public async Task<RenewalHistoryPage?> HistoryAsync(string owner, int licenseId, RenewalHistoryQuery query)
    {
        if (await LicenseAsync(owner, licenseId) is null) return null;
        UtcDateRange.Validate(query.From, query.To);
        if (query.Currency is not null) currencies.Validate(query.Currency);
        var rows = db.Set<RenewalHistory>().AsNoTracking().Include(x => x.Purchase.Order).Where(x => x.LicenseId == licenseId);
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Purchase.OfferName.Contains(query.Q));
        if (query.From.HasValue) rows = rows.Where(x => x.AppliedAtUtc >= query.From.Value);
        if (query.To.HasValue) rows = rows.Where(x => x.AppliedAtUtc < query.To.Value);
        if (query.Currency is not null) rows = rows.Where(x => x.Purchase.Order.Currency == query.Currency);
        var items = await rows.OrderByDescending(x => x.OrderId).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        return new(items.Take(query.PageSize).ToList(), query, items.Count > query.PageSize, licenseId);
    }
}
