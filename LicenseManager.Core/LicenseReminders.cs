public enum ExpiryReminderKind { SevenDays, OneDay, Expired }
public class LicenseReminder
{
    public int LicenseId { get; set; }
    public string ExpiryVersion { get; set; } = "";
    public ExpiryReminderKind Kind { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
public class ReminderRun
{
    public int Id { get; set; }
    public DateTime? LastStartedUtc { get; set; }
    public DateTime? LastCompletedUtc { get; set; }
    public string Outcome { get; set; } = "Never run";
    public int GeneratedCount { get; set; }
    public int LastLicenseId { get; set; }
}
