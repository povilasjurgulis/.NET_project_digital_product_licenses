using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class SupportQuery : SearchQuery
{
    [EnumDataType(typeof(SupportStatus))] public SupportStatus? Status { get; set; }
    [EnumDataType(typeof(SupportKind))] public SupportKind? Kind { get; set; }
    [StringLength(100)] public string? ClientId { get; set; }
}
public class SupportForm
{
    [Required, StringLength(150)] public string Subject { get; set; } = "";
    [EnumDataType(typeof(SupportKind))] public SupportKind Kind { get; set; }
    [Range(1, int.MaxValue)] public int? LicenseId { get; set; }
    [Required, StringLength(2000)] public string Text { get; set; } = "";
}
public class SupportReply
{
    [Required, StringLength(2000)] public string Text { get; set; } = "";
}
public class SupportDecisionForm
{
    [Required, StringLength(500)] public string Reason { get; set; } = "";
    [EnumDataType(typeof(SupportStatus))] public SupportStatus Status { get; set; }
}
public record SupportList(List<SupportTicket> Items, SupportQuery Query, bool HasNext, bool IsAdmin);
public record SupportConversation(SupportTicket Ticket, List<SupportMessage> Messages, SearchQuery Query, bool HasNext, bool IsAdmin);

public static class SupportLabels
{
    public static string Status(SupportStatus status) => status == SupportStatus.WaitingForCustomer ? "Waiting for customer" : status.ToString();
    public static string Kind(SupportKind kind) => kind == SupportKind.DownloadReset ? "Download reset" : "General";
}
