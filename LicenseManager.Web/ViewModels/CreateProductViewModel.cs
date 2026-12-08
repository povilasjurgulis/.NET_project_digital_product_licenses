using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

public class CreateProductViewModel
{
    [Required, StringLength(100), Display(Name="Name")] public string Name { get; set; } = "";
    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture=true), Display(Name="Price (EUR, optional)")] public decimal? Price { get; set; }
    public List<CurrencyPriceInput> Prices { get; set; } = new();
    [StringLength(4000), Display(Name="Description")] public string? Description { get; set; }
    [Range(1,int.MaxValue), Display(Name="Category")] public int CategoryId { get; set; } = 1;
    [Required, StringLength(80), Display(Name="Type / tags")] public string Kind { get; set; } = "Presets";
    [Required, StringLength(200), Display(Name="After Effects compatibility")] public string Compatibility { get; set; } = "After Effects";
    [StringLength(500), Display(Name="Required plugins")] public string? RequiredPlugins { get; set; }
    [RegularExpression("^/images/(product-cover|transitions)\\.svg$"), Display(Name="Cover")] public string CoverPath { get; set; } = "/images/product-cover.svg";
    [BindNever, ValidateNever] public List<Category> Categories { get; set; } = new();
    [Range(1,int.MaxValue), Display(Name="License plan")] public int DefaultLicensePlanId { get; set; } = 1;
    [BindNever, ValidateNever] public List<LicensePlan> Plans { get; set; } = new();
}
public class CurrencyPriceInput
{
    [Required, RegularExpression("^[A-Z]{3}$")] public string Currency { get; set; } = "";
    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture=true)] public decimal? Amount { get; set; }
}
