public enum DownloadResult
{
    TransferStarted, Suspended, Expired, LimitReached, MissingFile,
    InvalidTicket, InvalidLicense, ReleaseUnavailable, Busy, AccountUnavailable
}

public class DownloadAttempt
{
    public long Id { get; set; }
    public string ClientId { get; set; } = "";
    public int? LicenseId { get; set; }
    public License? License { get; private set; }
    public int? ProductReleaseId { get; set; }
    public ProductRelease? ProductRelease { get; private set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? RemoteIpAddress { get; set; }
    public DownloadResult Result { get; set; }
}
