using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace LicenseManager.Web.ViewModels;

public class ReleaseForm
{
    [Required, StringLength(60), RegularExpression("^[a-zA-Z0-9._-]+$", ErrorMessage="Use letters, numbers, dots, underscores or hyphens."), Display(Name="Version")]
    public string VersionLabel { get; set; } = "";
    [StringLength(4000), Display(Name="Release notes")] public string? Changelog { get; set; }
    [ValidateNever] public IFormFile? File { get; set; }
}

public class ReleaseQuery : SearchQuery
{
    [EnumDataType(typeof(ReleaseStatus))] public ReleaseStatus? Status { get; set; }
}

public record PublicRelease(int Id, string VersionLabel, string Changelog, DateTime? PublishedAtUtc, long SizeBytes, string Sha256);

public class ReleaseListViewModel
{
    public int ProductId { get; init; }
    public ReleaseQuery Query { get; init; } = new();
    public List<ProductRelease> Items { get; init; } = new();
    public bool HasNext { get; init; }
}

public class PublicReleaseListViewModel
{
    public int ProductId { get; init; }
    public SearchQuery Query { get; init; } = new();
    public List<PublicRelease> Items { get; init; } = new();
    public bool HasNext { get; init; }
}
