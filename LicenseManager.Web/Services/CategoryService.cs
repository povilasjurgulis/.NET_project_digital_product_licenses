using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class CategoryService(AppDbContext db, AuditService audit)
{
    public async Task<CategoryListViewModel> ListAsync(SearchQuery query)
    {
        var rows = db.Categories.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Name.Contains(query.Q));
        var items = await rows.OrderBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        return new() { Query = query, Items = items.Take(query.PageSize).ToList(), HasNext = items.Count > query.PageSize };
    }

    public async Task SaveAsync(int? id, string name, bool archive = false)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 100) throw new BusinessException("Category names must contain 1–100 characters.");
        string normalized = name.ToUpperInvariant();
        await using var tx = await db.Database.BeginTransactionAsync();
        var category = id.HasValue ? await db.Categories.FindAsync(id.Value) : new Category();
        if (category is null) throw new BusinessException("Category not found.");
        if (!archive && await db.Categories.AnyAsync(x => x.NormalizedName == normalized && x.Id != (id ?? 0)))
            throw new BusinessException("A category with this name already exists.");
        string before = $"Name={category.Name}; Archived={category.IsArchived}";
        if (archive) category.IsArchived = true;
        else { category.Name = name; category.NormalizedName = normalized; }
        if (!id.HasValue) db.Categories.Add(category);
        await db.SaveChangesAsync();
        audit.Record(archive ? "Category.Archived" : id.HasValue ? "Category.Updated" : "Category.Created", "Category", category.Id.ToString(),
            "Category updated", before, $"Name={category.Name}; Archived={category.IsArchived}");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
