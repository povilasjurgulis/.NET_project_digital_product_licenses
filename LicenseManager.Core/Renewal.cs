public class RenewalOffer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int LicensePlanId { get; set; }
    public LicensePlan Plan { get; set; } = null!;
    public int AdditionalDays { get; set; }
    public int AdditionalDownloads { get; set; }
    public bool IsArchived { get; set; }
    public string Revision { get; set; } = Guid.NewGuid().ToString("N");
    public List<RenewalPrice> Prices { get; set; } = [];
}
public class RenewalPrice : ICurrencyPrice
{
    public PriceMode Mode { get; set; }
    public int RenewalOfferId { get; set; }
    public string Currency { get; set; } = "";
    public long AmountMinor { get; set; }
}
// Accepted terms belong to the unpaid renewal order, not the current editable offer.
public class RenewalPurchase
{
    public string? PriceProvenance { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int LicenseId { get; set; }
    public License License { get; set; } = null!;
    public int OfferId { get; set; }
    public string OfferName { get; set; } = "";
    public string OfferRevision { get; set; } = "";
    public string ProductName { get; set; } = "";
    public int AdditionalDays { get; set; }
    public int AdditionalDownloads { get; set; }
    public long AmountMinor { get; set; }
}
public class RenewalHistory
{
    public int OrderId { get; set; }
    public RenewalPurchase Purchase { get; set; } = null!;
    public int LicenseId { get; set; }
    public DateTime AppliedAtUtc { get; set; }
    public DateTime? PreviousExpiryUtc { get; set; }
    public DateTime? ResultingExpiryUtc { get; set; }
    public int PreviousLimit { get; set; }
    public int ResultingLimit { get; set; }
}
