using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class RenewalOfferService(AppDbContext db, CurrencyCatalog currencies, AuditService audit)
{
    public async Task<RenewalOfferList> ListAsync(SearchQuery query)
    {
        var rows = db.Set<RenewalOffer>().AsNoTracking().Include(x => x.Plan).Include(x => x.Prices).AsQueryable();
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Name.Contains(query.Q) || x.Plan.Name.Contains(query.Q));
        var items = await rows.OrderByDescending(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        return new(items.Take(query.PageSize).ToList(), query, items.Count > query.PageSize);
    }
    public Task<RenewalOffer?> GetAsync(int id) => db.Set<RenewalOffer>().AsNoTracking().Include(x => x.Prices).SingleOrDefaultAsync(x => x.Id == id);
    public async Task FillAsync(RenewalOfferForm form)
    {
        form.Plans = await db.LicensePlans.AsNoTracking().OrderByDescending(x => x.Id == form.LicensePlanId).ThenBy(x => x.Name).Take(100).ToListAsync();
        foreach (string currency in currencies.Supported)
            if (!form.Prices.Any(x => x.Currency == currency)) form.Prices.Add(new() { Currency = currency,Mode=form.Revision is null?(currency=="EUR"?PriceMode.Manual:PriceMode.Automatic):PriceMode.Unavailable });
    }
    public async Task SaveAsync(int? id, RenewalOfferForm form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new(form), errors, true)) throw new BusinessException(errors[0].ErrorMessage!);
        if (form.AdditionalDays == 0 && form.AdditionalDownloads == 0) throw new BusinessException("Provide additional validity days or download allowance.");
        if (form.Prices.Count != currencies.Supported.Count || form.Prices.Select(x => x.Currency).Distinct().Count() != form.Prices.Count || form.Prices.Any(x => !currencies.Supported.Contains(x.Currency)))
            throw new BusinessException("Provide each supported currency once.");
        if (!form.Prices.Any(x => x.Amount.HasValue)) throw new BusinessException("Configure at least one price. Blank means unavailable; zero means free.");
        foreach(var price in form.Prices)currencies.ValidateInput(price);
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await db.LicensePlans.AnyAsync(x => x.Id == form.LicensePlanId)) throw new BusinessException("Choose an existing license plan.");
        var offer = id.HasValue ? await db.Set<RenewalOffer>().Include(x => x.Prices).SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("Offer not found.") : new RenewalOffer();
        if (id.HasValue && offer.Revision != form.Revision) throw new BusinessException("This offer changed. Reopen it before saving.");
        string before = Describe(offer);
        offer.Name = form.Name.Trim(); offer.LicensePlanId = form.LicensePlanId;
        offer.AdditionalDays = form.AdditionalDays; offer.AdditionalDownloads = form.AdditionalDownloads;
        offer.Revision = Guid.NewGuid().ToString("N");
        currencies.Apply(offer.Prices,form.Prices);
        if (!id.HasValue) db.Add(offer);
        await db.SaveChangesAsync();
        audit.Record(id.HasValue ? "RenewalOffer.Edited" : "RenewalOffer.Created", "RenewalOffer", offer.Id.ToString(), form.Reason, before, Describe(offer));
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task ArchiveAsync(int id, bool archived, string reason)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var offer = await db.Set<RenewalOffer>().SingleOrDefaultAsync(x => x.Id == id) ?? throw new BusinessException("Offer not found.");
        string before = Describe(offer); offer.IsArchived = archived; offer.Revision = Guid.NewGuid().ToString("N");
        audit.Record("RenewalOffer.Archived", "RenewalOffer", id.ToString(), reason, before, Describe(offer));
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    private static string Describe(RenewalOffer offer) => $"Name={offer.Name}; Plan={offer.LicensePlanId}; Days={offer.AdditionalDays}; Allowance={offer.AdditionalDownloads}; Archived={offer.IsArchived}; Prices={string.Join(';', offer.Prices.Select(x => $"{x.Currency}:{x.Mode}:{x.AmountMinor}"))}";
}
