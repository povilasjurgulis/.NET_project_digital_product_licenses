public enum ReleaseStatus { Draft, Published, Archived }

public class ProductRelease
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; private set; } = null!;
    public string VersionLabel { get; set; } = "";
    public string Changelog { get; set; } = "";
    public ReleaseStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? PublishedAtUtc { get; set; }
    public string StorageKey { get; set; } = "";
    public string OriginalFileName { get; set; } = "";
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = "";
}
