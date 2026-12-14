namespace LicenseManager.Web.ViewModels;

// Viso užsakymo puslapio duomenys:
public class OrderDetailsViewModel
{
    public int OrderId { get; init; }
    public string Currency { get; init; } = "EUR";
    public OrderOrigin Origin { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public OrderPaymentStatus PaymentStatus { get; init; }

    public List<OrderLineViewModel> Items { get; init; } = new();

    public decimal Discount { get; init; }
    public string? CouponCode { get; init; }
    public RenewalPurchase? Renewal { get; init; }
    public decimal Subtotal => Renewal is null ? Items.Sum(item => item.Price) : Money.Euros(Renewal.AmountMinor);
    public decimal Total => Subtotal - Discount;
}

// Vienos užsakymo puslapio rodomos eilutės duomenys
public class OrderLineViewModel
{
    public string? BundleName {get;init;}
    public string PlanName { get; init; } = "";
    public int DownloadLimit { get; init; }
    public int? ValidityDays { get; init; }
    public string ProductName { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public string? LicenseKey { get; init; } // Gali būti null, nes neapmokėta eilutė dar neturės licencijos
}
