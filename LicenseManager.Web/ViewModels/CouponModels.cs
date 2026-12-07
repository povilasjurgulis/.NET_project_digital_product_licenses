using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class CouponForm
{
    [Required, RegularExpression("^[A-Za-z0-9_-]{1,40}$", ErrorMessage = "Use 1–40 letters, numbers, underscores or hyphens.")]
    public string Code { get; set; } = "";
    [EnumDataType(typeof(CouponKind))] public CouponKind Kind { get; set; }
    [Range(typeof(decimal), "0.01", "1000000")] public decimal Value { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    [Range(typeof(decimal), "0", "1000000")] public decimal MinimumTotal { get; set; }
    [Range(1, 1000000)] public int? GlobalLimit { get; set; }
    [Range(1, 1000000)] public int? PerClientLimit { get; set; }
    [Range(1, int.MaxValue)] public int? ProductId { get; set; }
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
    [Required, StringLength(500)] public string Reason { get; set; } = "";
}
public record CouponList(List<Coupon> Items, SearchQuery Query, bool HasNext);
