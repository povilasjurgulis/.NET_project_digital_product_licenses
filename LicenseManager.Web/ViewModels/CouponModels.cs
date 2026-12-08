using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class CouponForm
{
    [RegularExpression("^(All|Product|Category)$")] public string Scope {get;set;}="All";
    [Required,RegularExpression("^[A-Z]{3}$")] public string Currency {get;set;}="EUR";
    [Required,RegularExpression("^[A-Z]{3}$")] public string MinimumCurrency {get;set;}="EUR";
    public bool UseScheduleFields {get;set;}
    public bool StartNow {get;set;}=true;
    public bool NoExpiry {get;set;}=true;
    [StringLength(100)] public string ScheduleTimezone {get;set;}="UTC";
    public DateTime? StartsAtLocal {get;set;}
    public DateTime? EndsAtLocal {get;set;}
    public bool UseLimitChoices {get;set;}
    public bool GlobalUnlimited {get;set;}=true;
    public bool ClientUnlimited {get;set;}=true;
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever] public List<Product> Products {get;set;}=new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever] public List<Category> Categories {get;set;}=new();
    [Required, RegularExpression("^[A-Za-z0-9_-]{1,40}$", ErrorMessage = "Use 1–40 letters, numbers, underscores or hyphens.")]
    public string Code { get; set; } = "";
    [EnumDataType(typeof(CouponKind))] public CouponKind Kind { get; set; }
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture=true)] public decimal Value { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    [Range(typeof(decimal), "0", "1000000", ParseLimitsInInvariantCulture=true)] public decimal MinimumTotal { get; set; }
    [Range(1, 1000000)] public int? GlobalLimit { get; set; }
    [Range(1, 1000000)] public int? PerClientLimit { get; set; }
    [Range(1, int.MaxValue)] public int? ProductId { get; set; }
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
    [Required, StringLength(500)] public string Reason { get; set; } = "";
}
public record CouponList(List<Coupon> Items, SearchQuery Query, bool HasNext);
