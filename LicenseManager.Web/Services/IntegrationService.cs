using Microsoft.EntityFrameworkCore;
using LicenseManager.Web.ViewModels;

namespace LicenseManager.Web.Services;

public class IntegrationQuery
{
    [System.ComponentModel.DataAnnotations.Range(1,10000)] public int Page {get;set;}=1;
    [System.ComponentModel.DataAnnotations.Range(1,50)] public int PageSize {get;set;}=20;
    [System.ComponentModel.DataAnnotations.StringLength(100)] public string? Q {get;set;}
}
public record ApiMoney(long AmountMinor,string Currency,int Precision=2);
public record ApiPage<T>(IReadOnlyList<T> Items,int Page,int PageSize,bool HasNext);
public class IntegrationService(AppDbContext db, CatalogService catalog, CurrencyCatalog currencies, TimeProvider clock)
{
    public async Task<object> CatalogAsync(IntegrationQuery query,string currency)
    {
        await currencies.LoadAsync();
        currency=currencies.Validate(currency);
        var data=await catalog.ListAsync(new CatalogQuery{Q=query.Q,Page=query.Page,PageSize=query.PageSize});
        return new ApiPage<object>(data.Items.Select(p=>(object)new {p.Id,p.Name,p.Description,
            Price=currencies.Price(p,currency) is decimal amount ? new ApiMoney(Money.Cents(amount),currency):null,
            Available=currencies.Price(p,currency).HasValue}).ToList(),query.Page,query.PageSize,data.HasNext);
    }
    public async Task<object> LicensesAsync(string owner,IntegrationQuery query)
    {
        var rows=db.Licenses.AsNoTracking().Include(x=>x.OrderItem).ThenInclude(x=>x.Order).Where(x=>x.OrderItem.Order.ClientId==owner);
        if(!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>x.OrderItem.ProductName.Contains(query.Q));
        var list=await rows.OrderByDescending(x=>x.LicenseId).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new ApiPage<object>(list.Take(query.PageSize).Select(x=>(object)new {x.LicenseId,x.ProductId,ProductName=x.OrderItem.ProductName,x.PlanName,
            x.IsActive,ExpiresAtUtc=x.ExpiresAtUtc.HasValue?DateTime.SpecifyKind(x.ExpiresAtUtc.Value,DateTimeKind.Utc):(DateTime?)null,RemainingDownloads=Math.Max(0,x.DownloadLimit-x.DownloadCount),
            DownloadStatus=DownloadEligibility.Check(x,clock.GetUtcNow().UtcDateTime)?.ToString()??"Eligible"}).ToList(),query.Page,query.PageSize,list.Count>query.PageSize);
    }
    public async Task<object> OrdersAsync(string owner,IntegrationQuery query)
    {
        var rows=db.Orders.AsNoTracking().Include(x=>x.Items).Include(x=>x.Renewal).Where(x=>x.ClientId==owner);
        if(!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>(x.Items.Any(i=>i.ProductName.Contains(query.Q)) || x.Renewal != null && x.Renewal.ProductName.Contains(query.Q)));
        var list=await rows.OrderByDescending(x=>x.OrderId).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new ApiPage<object>(list.Take(query.PageSize).Select(x=>(object)new {x.OrderId,CreatedAtUtc=DateTime.SpecifyKind(x.OrderCreationDate,DateTimeKind.Utc),
            Status=x.PaymentStatus.ToString(),Origin=x.Origin.ToString(),Total=new ApiMoney((x.Renewal == null ? x.Items.Sum(i=>Money.Cents(i.PriceAtTheTime)) : x.Renewal.AmountMinor)-Money.Cents(x.Discount),x.Currency),
            Renewal=x.Renewal == null ? null : new { x.Renewal.LicenseId, x.Renewal.OfferName, x.Renewal.AdditionalDays, x.Renewal.AdditionalDownloads },
            Items=x.Items.Select(i=>new{i.ProductId,Name=i.ProductName,Price=new ApiMoney(Money.Cents(i.PriceAtTheTime),x.Currency)})}).ToList(),query.Page,query.PageSize,list.Count>query.PageSize);
    }
    public async Task<bool> ValidateAsync(string owner,string key)
    {
        var license=await db.Licenses.AsNoTracking().Include(x=>x.OrderItem).ThenInclude(x=>x.Order)
            .SingleOrDefaultAsync(x=>x.LicenseKey==key && x.OrderItem.Order.ClientId==owner);
        return license is not null && DownloadEligibility.Check(license,clock.GetUtcNow().UtcDateTime) is null;
    }
}
