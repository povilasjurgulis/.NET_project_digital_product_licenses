using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class CatalogService(AppDbContext db)
{
    public async Task<CatalogListViewModel> ListAsync(CatalogQuery query, bool admin = false)
    {
        var rows = db.Products.AsNoTracking().Include(x=>x.CurrencyPrices).Include(x => x.Category).Include(x=>x.DefaultLicensePlan).AsQueryable();
        if (!admin) rows = rows.Where(x => !x.IsArchived && !x.Category.IsArchived && !x.DefaultLicensePlan.IsArchived);
        else if (query.Archived.HasValue) rows = rows.Where(x => x.IsArchived == query.Archived.Value);
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Name.Contains(query.Q) || x.Description.Contains(query.Q) || x.Kind.Contains(query.Q));
        if (query.CategoryId.HasValue) rows = rows.Where(x => x.CategoryId == query.CategoryId);
        if (!string.IsNullOrWhiteSpace(query.Compatibility)) rows = rows.Where(x => x.Compatibility.Contains(query.Compatibility));
        rows = query.Sort switch
        {
            "name" => rows.OrderBy(x => x.Name).ThenBy(x => x.Id),
            "oldest" => rows.OrderBy(x => x.Id),
            _ => rows.OrderByDescending(x => x.Id)
        };
        var items = await rows.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        return new() { Query = query, Items = items.Take(query.PageSize).ToList(), HasNext = items.Count > query.PageSize,
            Categories = await db.Categories.AsNoTracking().Where(x => !x.IsArchived).OrderBy(x => x.Name).Take(100).ToListAsync() };
    }

    public Task<Product?> GetAsync(int id, bool admin = false) => db.Products.AsNoTracking().Include(x=>x.CurrencyPrices).Include(x => x.Category).Include(x=>x.DefaultLicensePlan)
        .SingleOrDefaultAsync(x => x.Id == id && (admin || (!x.IsArchived && !x.Category.IsArchived && !x.DefaultLicensePlan.IsArchived)));
}
