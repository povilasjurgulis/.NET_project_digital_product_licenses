using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class LicensePlanForm
{
    public bool UseExpiryChoice {get;set;}
    public bool NoExpiry {get;set;}=true;
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Range(0,1000000)] public int DownloadLimit { get; set; } = 3;
    [Range(1,36500)] public int? ValidityDays { get; set; }
}
public class PlanListViewModel
{
    public SearchQuery Query { get; init; } = new();
    public List<LicensePlan> Items { get; init; } = new();
    public bool HasNext { get; init; }
}
public class LicenseAdminQuery : SearchQuery
{
    [RegularExpression("^(all|active|suspended|expired|limit)$")] public string Status { get; set; } = "all";
    [StringLength(100)] public string? ClientId { get; set; }
    [Range(1,int.MaxValue)] public int? ProductId { get; set; }
}
public class AdminLicenseListViewModel
{
    public List<NamedChoice> Products {get;init;}=new();
    public List<NamedChoice> Customers {get;init;}=new();
    public LicenseAdminQuery Query { get; init; } = new();
    public List<License> Items { get; init; } = new();
    public bool HasNext { get; init; }
}
public class LicenseChangeForm
{
    [Required, StringLength(500)] public string Reason { get; set; } = "";
    [Range(0,1000000)] public int? DownloadLimit { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
}
public class BulkLicenseForm
{
    [Required, MinLength(1), MaxLength(100)] public int[] Ids { get; set; } = Array.Empty<int>();
    [Required, RegularExpression("^(Suspend|Activate)$")] public string Action { get; set; } = "";
    [Required, StringLength(500)] public string Reason { get; set; } = "";
}
public class GrantLicenseForm
{
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever] public List<Product> Products {get;set;}=new();
    [Required, EmailAddress, StringLength(256)] public string ClientEmail { get; set; } = "";
    [Range(1,int.MaxValue)] public int ProductId { get; set; }
    [Required, StringLength(500)] public string Reason { get; set; } = "";
}
public class AdminLicenseDetailsViewModel
{
    public License License { get; init; } = null!;
    public AuditListViewModel History { get; init; } = new();
}
