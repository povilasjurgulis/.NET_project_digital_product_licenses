using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class CatalogQuery : SearchQuery
{
    [Range(1, int.MaxValue)] public int? CategoryId { get; set; }
    [StringLength(100)] public string? Compatibility { get; set; }
    [RegularExpression("^(newest|oldest|name)$")] public string Sort { get; set; } = "newest";
    public bool? Archived { get; set; }
}

public class CatalogListViewModel
{
    public CatalogQuery Query { get; init; } = new();
    public List<Product> Items { get; init; } = new();
    public List<Category> Categories { get; init; } = new();
    public bool HasNext { get; init; }
}

public class CategoryForm
{
    [Required, StringLength(100), Display(Name = "Name")]
    public string Name { get; set; } = "";
}

public class CategoryListViewModel
{
    public SearchQuery Query { get; init; } = new();
    public List<Category> Items { get; init; } = new();
    public bool HasNext { get; init; }
}
