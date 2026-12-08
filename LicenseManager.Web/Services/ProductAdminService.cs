using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class ProductAdminService(AppDbContext db, AuditService audit, CurrencyCatalog? currencies = null)
{
    public async Task FillChoicesAsync(CreateProductViewModel model)
    {
        foreach(var code in (currencies ?? CurrencyCatalog.Default).Supported.Where(x=>x!="EUR"))
            if(!model.Prices.Any(x=>x.Currency==code))model.Prices.Add(new(){Currency=code});
        model.Categories = await db.Categories.AsNoTracking().Where(x => !x.IsArchived).OrderBy(x => x.Name).Take(100).ToListAsync();
        model.Plans = await db.LicensePlans.AsNoTracking().Where(x=>!x.IsArchived).OrderBy(x=>x.Name).Take(100).ToListAsync();
    }

    public async Task<CreateProductViewModel?> GetFormAsync(int id)
    {
        var p = await db.Products.AsNoTracking().Include(x=>x.CurrencyPrices).SingleOrDefaultAsync(x => x.Id == id);
        return p is null ? null : new() { Name=p.Name, Price=p.HasEurPrice?p.Price:null, Prices=p.CurrencyPrices.Select(x=>new CurrencyPriceInput{Currency=x.Currency,Amount=Money.Euros(x.AmountMinor)}).ToList(), Description=p.Description, CategoryId=p.CategoryId,
            Kind=p.Kind, Compatibility=p.Compatibility, RequiredPlugins=p.RequiredPlugins, CoverPath=p.CoverPath, DefaultLicensePlanId=p.DefaultLicensePlanId };
    }

    public async Task<int> CreateAsync(CreateProductViewModel model)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await ValidateAsync(model);
        var product = new Product(model.Name.Trim(), model.Price ?? 0m);
        Apply(product, model);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        audit.Record("Product.Created", "Product", product.Id.ToString(), "Product created", "", Summary(product));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return product.Id;
    }

    public async Task UpdateAsync(int id, CreateProductViewModel model)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        await ValidateAsync(model);
        var p = await db.Products.Include(x=>x.CurrencyPrices).SingleOrDefaultAsync(x=>x.Id==id) ?? throw new BusinessException("Product not found.");
        string before = Summary(p);
        Apply(p, model);
        audit.Record("Product.Updated", "Product", id.ToString(), "Product updated", before, Summary(p));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task ArchiveAsync(int id, bool archived)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var p = await db.Products.Include(x=>x.CurrencyPrices).SingleOrDefaultAsync(x=>x.Id==id) ?? throw new BusinessException("Product not found.");
        string before=Summary(p);
        p.IsArchived=archived;
        audit.Record(archived ? "Product.Archived" : "Product.Restored", "Product", id.ToString(), "Product visibility changed", before, Summary(p));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private async Task ValidateAsync(CreateProductViewModel m)
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(m, new(m), results, true))
            throw new BusinessException("Check the product fields.");
        var catalog=currencies ?? CurrencyCatalog.Default;
        if(m.Price.HasValue)catalog.Minor(m.Price.Value);
        if(m.Prices.Count>30 || m.Prices.Select(x=>x.Currency).Distinct().Count()!=m.Prices.Count)throw new BusinessException("Choose each currency once.");
        foreach(var price in m.Prices)
        {
            catalog.Validate(price.Currency);
            if(price.Currency=="EUR")throw new BusinessException("Use the EUR price field for EUR.");
            if(price.Amount.HasValue)catalog.Minor(price.Amount.Value);
        }
        if (!await db.Categories.AnyAsync(x => x.Id == m.CategoryId && !x.IsArchived))
            throw new BusinessException("Choose an active category.");
        if (!await db.LicensePlans.AnyAsync(x => x.Id == m.DefaultLicensePlanId && !x.IsArchived))
            throw new BusinessException("Choose an active license plan.");
    }

    private void Apply(Product p, CreateProductViewModel m)
    {
        p.Name=m.Name.Trim(); p.HasEurPrice=m.Price.HasValue; if(m.Price.HasValue)p.Price=m.Price.Value; p.Description=m.Description?.Trim() ?? "";
        p.CategoryId=m.CategoryId; p.Kind=m.Kind.Trim(); p.Compatibility=m.Compatibility.Trim();
        p.RequiredPlugins=m.RequiredPlugins?.Trim() ?? ""; p.CoverPath=m.CoverPath;
        p.DefaultLicensePlanId=m.DefaultLicensePlanId;
        foreach(var input in m.Prices)
        {
            var existing=p.CurrencyPrices.SingleOrDefault(x=>x.Currency==input.Currency);
            if(input.Amount.HasValue)
            {
                if(existing is null){existing=new(){Currency=input.Currency};p.CurrencyPrices.Add(existing);}
                existing.AmountMinor=(currencies ?? CurrencyCatalog.Default).Minor(input.Amount.Value);
            }
            else if(existing is not null){p.CurrencyPrices.Remove(existing);db.Remove(existing);}
        }
    }

    private static string Summary(Product p) => $"Name={p.Name}; EUR={(p.HasEurPrice?p.Price.ToString(CultureInfo.InvariantCulture):"Missing")}; Prices={string.Join(",",p.CurrencyPrices.Select(x=>$"{x.Currency}:{x.AmountMinor}"))}; Category={p.CategoryId}; Plan={p.DefaultLicensePlanId}; Kind={p.Kind}; Compatibility={p.Compatibility}; Plugins={p.RequiredPlugins}; Cover={p.CoverPath}; Archived={p.IsArchived}; Description={p.Description}";
}
