namespace LicenseManager.Web.ViewModels;
// Čia bus vienos eilutės duomenys puslapyje „Mano licencijos“:
public class MyLicenseViewModel
{
    public int LicenseId { get; init; }

    public int OrderId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string LicenseKey { get; init; } = string.Empty;

    public bool IsActive { get; init; }

    public int DownloadCount { get; init; }

    public int DownloadLimit { get; init; }
}