using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class DownloadQuery : SearchQuery
{
    [EnumDataType(typeof(DownloadResult))] public DownloadResult? Result { get; set; }
    [Range(1,int.MaxValue)] public int? LicenseId { get; set; }
    [StringLength(100)] public string? ClientId { get; set; }
}
public class DownloadHistoryViewModel
{
    public List<NamedChoice> Licenses {get;set;}=new();
    public List<NamedChoice> Customers {get;set;}=new();
    public DownloadQuery Query { get; init; } = new();
    public List<DownloadAttempt> Items { get; init; } = new();
    public bool HasNext { get; init; }
    public bool IsAdmin { get; init; }
}
public class ClientLicenseDetailsViewModel
{
    public MyLicenseViewModel License { get; init; } = null!;
    public PublicReleaseListViewModel Releases { get; init; } = new();
}

public record DownloadAvailability(int? LatestReleaseId, int Remaining, string Status, string? Reason, bool CanRequestReset = false)
{
    public bool CanDownload => LatestReleaseId.HasValue && Reason is null;
}

public static class DownloadMessages
{
    public static string Describe(DownloadResult result) => result switch
    {
        DownloadResult.TransferStarted=>"Transfer started",
        DownloadResult.Suspended=>"License suspended.",
        DownloadResult.Expired=>"License expired.",
        DownloadResult.LimitReached=>"Download limit reached.",
        DownloadResult.MissingFile=>"File unavailable. No download was used.",
        DownloadResult.ReleaseUnavailable=>"This release is unavailable.",
        DownloadResult.Busy=>"The service is busy. Please try again.",
        DownloadResult.AccountUnavailable=>"Your account is unavailable. Contact support.",
        _=>"This download link is invalid, expired or unavailable to your account."
    };
}
