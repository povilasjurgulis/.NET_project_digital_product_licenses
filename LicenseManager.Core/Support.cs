public enum SupportKind { General, DownloadReset }
public enum SupportStatus { Open, WaitingForCustomer, Resolved, Closed }
public enum ResetDecision { Pending, Approved, Rejected }
public class SupportTicket
{
    public int Id { get; set; }
    public string ClientId { get; set; } = "";
    public string Subject { get; set; } = "";
    public SupportKind Kind { get; set; }
    public int? LicenseId { get; set; }
    public License? License { get; set; }
    public SupportStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public ResetDecision Decision { get; set; }
    public string? DecisionReason { get; set; }
    public string? DecisionMessage { get; set; }
    public long CustomerActivityVersion { get; set; }
    public string? DecidedBy { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string Revision { get; set; } = Guid.NewGuid().ToString("N");
}
public class SupportMessage
{
    public int Id { get; set; }
    public int SupportTicketId { get; set; }
    public string AuthorId { get; set; } = "";
    public bool IsAdmin { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string Text { get; set; } = "";
}
