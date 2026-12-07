using System.ComponentModel.DataAnnotations;

namespace LicenseManager.Web.ViewModels;

public class SearchQuery
{
    [StringLength(100)] public string? Q { get; set; }
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
}

public class AuditQuery : SearchQuery
{
    [StringLength(100)] public string? Actor { get; set; }
    [StringLength(100)] public string? EntityType { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public class AuditListViewModel
{
    public AuditQuery Query { get; init; } = new();
    public List<AuditEntry> Items { get; init; } = new();
    public bool HasNext { get; init; }
}
