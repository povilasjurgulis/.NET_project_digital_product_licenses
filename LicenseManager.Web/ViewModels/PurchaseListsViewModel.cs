namespace LicenseManager.Web.ViewModels;

public class LicenseListViewModel
{
    public List<MyLicenseViewModel> Items { get; init; } = new();
    public int Page { get; init; }
    public bool HasNext { get; init; }
    public string? Search { get; init; }
    public bool? IsActive { get; init; }
}

public class OrderSummaryViewModel
{
    public OrderOrigin Origin { get; init; }
    public int OrderId { get; init; }
    public DateTime CreatedAtUtc { get; init; }
    public OrderPaymentStatus PaymentStatus { get; init; }
}

public class OrderListViewModel
{
    public List<OrderSummaryViewModel> Items { get; init; } = new();
    public int Page { get; init; }
    public bool HasNext { get; init; }
    public OrderPaymentStatus? Status { get; init; }
}
