public class DownloadTicket
{
    public long Id { get; set; }
    public string TokenHash { get; set; } = "";
    public string ClientId { get; set; } = "";
    public int LicenseId { get; set; }
    public License License { get; private set; } = null!;
    public int ProductReleaseId { get; set; }
    public ProductRelease ProductRelease { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
}
