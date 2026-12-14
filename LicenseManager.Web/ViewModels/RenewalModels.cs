using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LicenseManager.Web.ViewModels;

public class RenewalOfferForm
{
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Range(1, int.MaxValue)] public int LicensePlanId { get; set; }
    [Range(0, 3650)] public int AdditionalDays { get; set; }
    [Range(0, 100000)] public int AdditionalDownloads { get; set; }
    public List<CurrencyPriceInput> Prices { get; set; } = [];
    [Required, StringLength(500)] public string Reason { get; set; } = "";
    public string? Revision { get; set; }
    [ValidateNever] public List<LicensePlan> Plans { get; set; } = [];
}
public record RenewalOfferList(List<RenewalOffer> Items, SearchQuery Query, bool HasNext);
public record RenewalPreview(License License, RenewalOffer Offer, string Currency, long AmountMinor,
    DateTime? ResultingExpiryUtc, int ResultingLimit, string Fingerprint,string? PriceProvenance=null);
public record RenewalCheckoutPage(RenewalPreview Preview, string ReviewToken);
public class RenewalHistoryQuery : SearchQuery
{
    [DataType(DataType.Date)] public DateTime? From { get; set; }
    [DataType(DataType.Date)] public DateTime? To { get; set; }
    [RegularExpression("^[A-Z]{3}$")] public string? Currency { get; set; }
}
public record RenewalHistoryPage(List<RenewalHistory> Items, RenewalHistoryQuery Query, bool HasNext, int LicenseId)
{
    public int Page => Query.Page;
}

public record RenewalOffersPage(List<RenewalPreview> Items, SearchQuery Query, bool HasNext, int LicenseId, string Currency, string? UnavailableReason);
