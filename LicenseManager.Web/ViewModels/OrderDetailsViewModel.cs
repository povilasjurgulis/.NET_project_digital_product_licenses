namespace LicenseManager.Web.ViewModels;

// Viso užsakymo puslapio duomenys:
public class OrderDetailsViewModel
{
    public int OrderId { get; init; }
    public OrderOrigin Origin { get; init; }

    public DateTime CreatedAtUtc { get; init; }

    public OrderPaymentStatus PaymentStatus { get; init; }

    public List<OrderLineViewModel> Items { get; init; } = new();

    public decimal Total => Items.Sum(item => item.Price);
}

// Vienos užsakymo puslapio rodomos eilutės duomenys
public class OrderLineViewModel
{
    public string ProductName { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public string? LicenseKey { get; init; } // Gali būti null, nes neapmokėta eilutė dar neturės licencijos
}
