public enum ReviewStatus { Pending, Approved, Rejected }
public class Review
{
    public long CustomerActivityVersion { get; set; } = 1;
    public int Id { get; set; }
    public string ClientId { get; set; } = "";
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Rating { get; set; }
    public string Text { get; set; } = "";
    public ReviewStatus Status { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public string? ModerationReason { get; set; }
    public string Revision { get; set; } = Guid.NewGuid().ToString("N");
}
