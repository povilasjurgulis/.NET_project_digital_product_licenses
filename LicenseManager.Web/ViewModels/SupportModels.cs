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
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever] public List<MyLicenseViewModel> LicenseChoices { get; set; } = new();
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
    [StringLength(1000), Display(Name="Message to customer")] public string? CustomerMessage { get; set; }
    [Required, StringLength(500)] public string Reason { get; set; } = "";
    [EnumDataType(typeof(SupportStatus))] public SupportStatus Status { get; set; }
}
public record SupportList(List<SupportTicket> Items, SupportQuery Query, bool HasNext, bool IsAdmin)
{public HashSet<int> UnreadIds {get;init;} = new();}
public record SupportContext(string Product,string CustomerEmail,int? LicenseId,int Used,int Limit,string RequestReason);
public record SupportConversation(SupportTicket Ticket, List<SupportMessage> Messages, SearchQuery Query, bool HasNext, bool IsAdmin)
{public SupportContext Context {get;init;}=new("","",null,0,0,"");}

public static class SupportLabels
{
    public static string Status(SupportStatus status) => status == SupportStatus.WaitingForCustomer ? "Waiting for customer" : status.ToString();
    public static string Kind(SupportKind kind) => kind == SupportKind.DownloadReset ? "Download reset" : "General";
}
