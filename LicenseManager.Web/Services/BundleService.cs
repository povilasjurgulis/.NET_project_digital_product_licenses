using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class BundleForm
{
    [Required,StringLength(100)] public string Name {get;set;}="";
    [StringLength(4000)] public string? Description {get;set;}
    public int[] ProductIds {get;set;}=[];
    public List<CurrencyPriceInput> Prices {get;set;}=[];
    [Required,StringLength(500)] public string Reason {get;set;}="";
    public string? Revision {get;set;}
    [ValidateNever] public List<NamedChoice> Products {get;set;}=[];
}
public record BundlePage(List<ProductBundle> Items,SearchQuery Query,bool HasNext,bool Admin);
public record BundleLineSnapshot(int BundleId,string Name,long TotalMinor,int CartId);
public class BundleService(AppDbContext db,CurrencyCatalog currencies,AuditService audit)
{
    public static bool Available(ProductBundle bundle)=>!bundle.IsArchived && bundle.Components.Count>=2 && bundle.Components.All(x=>!x.Product.IsArchived && !x.Product.Category.IsArchived && !x.Product.DefaultLicensePlan.IsArchived);
    private IQueryable<ProductBundle> Rows()=>db.Set<ProductBundle>().AsNoTracking().Include(x=>x.Prices).Include(x=>x.Components).ThenInclude(x=>x.Product.Category).Include(x=>x.Components).ThenInclude(x=>x.Product.DefaultLicensePlan);
    public async Task<BundlePage> ListAsync(SearchQuery query,bool admin=false)
    {
        var rows=Rows();if(!admin)rows=rows.Where(x=>!x.IsArchived && x.Components.Count()>=2 && x.Components.All(c=>!c.Product.IsArchived && !c.Product.Category.IsArchived && !c.Product.DefaultLicensePlan.IsArchived));
        if(!string.IsNullOrWhiteSpace(query.Q))rows=rows.Where(x=>x.Name.Contains(query.Q));
        var result=await rows.OrderByDescending(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new(result.Take(query.PageSize).ToList(),query,result.Count>query.PageSize,admin);
    }
    public async Task<ProductBundle?> GetAsync(int id,bool admin=false)
    {var bundle=await Rows().SingleOrDefaultAsync(x=>x.Id==id);return bundle is not null && (admin||Available(bundle))?bundle:null;}
    public async Task FillAsync(BundleForm form)
    {
        form.Products=await new NamedChoicesService(db).ProductsAsync();
        var selected=await db.Products.AsNoTracking().Where(x=>form.ProductIds.Contains(x.Id)).Select(x=>new{x.Id,x.Name}).ToListAsync();
        foreach(var p in selected.Where(x=>!form.Products.Any(y=>y.Value==x.Id.ToString())))form.Products.Add(new(p.Id.ToString(),p.Name));
        foreach(var currency in currencies.Supported)if(!form.Prices.Any(x=>x.Currency==currency))form.Prices.Add(new(){Currency=currency});
    }
    public async Task<int> SaveAsync(int? id,BundleForm form)
    {
        var errors=new List<ValidationResult>();if(!Validator.TryValidateObject(form,new(form),errors,true))throw new BusinessException(errors[0].ErrorMessage!);
        if(form.ProductIds.Length is <2 or >20 || form.ProductIds.Distinct().Count()!=form.ProductIds.Length)throw new BusinessException("Choose 2–20 distinct products.");
        if(form.Prices.Count!=currencies.Supported.Count || form.Prices.Select(x=>x.Currency).Distinct().Count()!=form.Prices.Count || form.Prices.Any(x=>!currencies.Supported.Contains(x.Currency)))throw new BusinessException("Use each supported currency once.");
        if(!form.Prices.Any(x=>x.Amount.HasValue))throw new BusinessException("Configure at least one bundle price.");
        foreach(var price in form.Prices.Where(x=>x.Amount.HasValue))currencies.Minor(price.Amount!.Value);
        await using var tx=await db.Database.BeginTransactionAsync();
        if(await db.Products.CountAsync(x=>form.ProductIds.Contains(x.Id) && !x.IsArchived && !x.Category.IsArchived && !x.DefaultLicensePlan.IsArchived)!=form.ProductIds.Length)throw new BusinessException("Choose available products with active categories and plans.");
        var bundle=id.HasValue?await db.Set<ProductBundle>().Include(x=>x.Components).Include(x=>x.Prices).SingleOrDefaultAsync(x=>x.Id==id)??throw new BusinessException("Bundle not found."):new ProductBundle();
        if(id.HasValue && bundle.Revision!=form.Revision)throw new BusinessException("This bundle changed. Reopen it before saving.");
        string before=$"Name={bundle.Name}; Archived={bundle.IsArchived}; Revision={bundle.Revision}";
        bundle.Name=form.Name.Trim();bundle.Description=form.Description?.Trim()??"";bundle.Revision=Guid.NewGuid().ToString("N");
        foreach(var removed in bundle.Components.Where(x=>!form.ProductIds.Contains(x.ProductId)).ToList()){bundle.Components.Remove(removed);db.Remove(removed);}
        foreach(int product in form.ProductIds.Where(x=>!bundle.Components.Any(c=>c.ProductId==x)))bundle.Components.Add(new(){ProductId=product});
        foreach(var old in bundle.Prices.ToList()){
            var price=form.Prices.Single(x=>x.Currency==old.Currency);
            if(price.Amount.HasValue)old.AmountMinor=currencies.Minor(price.Amount.Value);else{bundle.Prices.Remove(old);db.Remove(old);}
        }
        foreach(var price in form.Prices.Where(x=>x.Amount.HasValue && !bundle.Prices.Any(p=>p.Currency==x.Currency)))bundle.Prices.Add(new(){Currency=price.Currency,AmountMinor=currencies.Minor(price.Amount!.Value)});
        if(!id.HasValue)db.Add(bundle);await db.SaveChangesAsync();
        audit.Record(id.HasValue?"Bundle.Edited":"Bundle.Created","ProductBundle",bundle.Id.ToString(),form.Reason,before,$"Name={bundle.Name}; Products={string.Join(',',form.ProductIds.Order())}; Prices={string.Join(';',bundle.Prices.Select(x=>$"{x.Currency}:{x.AmountMinor}"))}");
        await db.SaveChangesAsync();await tx.CommitAsync();return bundle.Id;
    }
    public async Task ArchiveAsync(int id,string reason,bool archived)
    {
        await using var tx=await db.Database.BeginTransactionAsync();var bundle=await db.Set<ProductBundle>().SingleOrDefaultAsync(x=>x.Id==id)??throw new BusinessException("Bundle not found.");
        bool before=bundle.IsArchived;bundle.IsArchived=archived;bundle.Revision=Guid.NewGuid().ToString("N");
        audit.Record("Bundle.Archive","ProductBundle",id.ToString(),reason,$"Archived={before}",$"Archived={archived}");await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public static async Task<List<BundleCartItem>> CartAsync(AppDbContext db,string client)=>await db.Set<BundleCartItem>().AsNoTracking().Where(x=>x.ClientId==client).OrderBy(x=>x.Id).Take(101)
        .Include(x=>x.Bundle.Prices).Include(x=>x.Bundle.Components).ThenInclude(x=>x.Product.Category).Include(x=>x.Bundle.Components).ThenInclude(x=>x.Product.DefaultLicensePlan).ToListAsync();
    public static async Task AssertNoOverlapAsync(AppDbContext db,string client,IEnumerable<int> productIds)
    {
        int[] requested=productIds.ToArray();var cart=await CartAsync(db,client);
        int[] all=cart.SelectMany(x=>x.Bundle.Components.Select(c=>c.ProductId)).Concat(await db.CartItems.Where(x=>x.ClientId==client).Select(x=>x.ProductId).ToListAsync()).ToArray();
        if(all.Intersect(requested).Any())throw new BusinessException("A product in this selection is already in your cart, individually or in a bundle. Remove the overlapping item first.");
        if(all.Length+requested.Length>100)throw new BusinessException("Your cart holds up to 100 included products.");
    }
    public async Task AddAsync(string client,int id,string currency)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        if(await db.Set<BundleCartItem>().AnyAsync(x=>x.ClientId==client && x.ProductBundleId==id))return;
        var bundle=await GetAsync(id)??throw new BusinessException("Bundle unavailable.");
        var state=await db.CartStates.FindAsync(client);currency=currencies.Validate(state?.Currency??currency);
        if(!bundle.Prices.Any(x=>x.Currency==currency))throw new BusinessException($"{bundle.Name} has no {currency} price. Choose another currency.");
        await AssertNoOverlapAsync(db,client,bundle.Components.Select(x=>x.ProductId));
        if(state is null)db.CartStates.Add(new(){ClientId=client,Currency=currency});
        db.Add(new BundleCartItem{ClientId=client,ProductBundleId=id});await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task RemoveAsync(string client,int id)
    {
        await using var tx=await db.Database.BeginTransactionAsync();await db.Set<BundleCartItem>().Where(x=>x.ClientId==client && x.ProductBundleId==id).ExecuteDeleteAsync();
        if(!await db.CartItems.AnyAsync(x=>x.ClientId==client) && !await db.Set<BundleCartItem>().AnyAsync(x=>x.ClientId==client))await db.CartStates.Where(x=>x.ClientId==client).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.CouponCode,(string?)null));
        await tx.CommitAsync();
    }
    public static IEnumerable<PriceLine> Expand(BundleCartItem cart,string currency)
    {
        if(!Available(cart.Bundle))throw new BusinessException($"{cart.Bundle.Name} is unavailable. Remove it from your cart.");
        long total=cart.Bundle.Prices.SingleOrDefault(x=>x.Currency==currency)?.AmountMinor??throw new BusinessException($"{cart.Bundle.Name} has no {currency} price. Choose another currency or remove it from your cart.");
        var products=cart.Bundle.Components.OrderBy(x=>x.ProductId).ToList();
        // Equal component allocation; ascending ProductId receives any remainder cents. Exact sum, even for free bundles.
        for(int i=0;i<products.Count;i++)yield return new(products[i].Product,Money.Euros(total/products.Count+(i<total%products.Count?1:0)),null,new(cart.ProductBundleId,cart.Bundle.Name,total,cart.Id));
    }
}
