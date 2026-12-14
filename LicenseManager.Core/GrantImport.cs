public enum GrantImportStatus { Preview, Completed }
public class GrantImportBatch
{
    public string Id { get; set; } = "";
    public string AdministratorId { get; set; } = "";
    public GrantImportStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string Reason { get; set; } = "";
    public int RowCount { get; set; }
    public int ErrorCount { get; set; }
}
public class GrantImportRow
{
    public string GrantImportBatchId { get; set; } = "";
    public int RowNumber { get; set; }
    public string CustomerEmail { get; set; } = "";
    public string? ClientId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string PlanName { get; set; } = "";
    public string TermsFingerprint { get; set; } = "";
    public int? LimitOverride { get; set; }
    public int? ValidityOverride { get; set; }
    public int EffectiveLimit { get; set; }
    public int? EffectiveValidityDays { get; set; }
    public bool ExistingOwnership { get; set; }
    public string? Error { get; set; }
    public int? LicenseId { get; set; }
}
