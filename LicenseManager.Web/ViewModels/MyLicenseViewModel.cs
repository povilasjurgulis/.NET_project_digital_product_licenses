namespace LicenseManager.Web.ViewModels;
// Čia bus vienos eilutės duomenys puslapyje „Mano licencijos“:
public class MyLicenseViewModel
{
    public int? PendingResetId {get;set;}
    public DateTime? ExpiresAtUtc { get; init; }
    public string PlanName { get; init; } = "";
    public int ProductId { get; init; }
    public string CoverPath { get; init; } = "";
    public OrderOrigin Origin { get; init; }
    public DownloadAvailability Download { get; set; } = new(null, 0, "Unavailable", "Download unavailable.");
    public string? ExpiryNotice { get; set; }
    public int LicenseId { get; init; }

    public int OrderId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string LicenseKey { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public int DownloadCount { get; init; }

    public int DownloadLimit { get; init; }
}
