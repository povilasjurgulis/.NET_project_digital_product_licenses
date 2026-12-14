using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class CartService(AppDbContext db, CurrencyCatalog? currencies = null)
{
    private CurrencyCatalog Currencies => currencies ?? CurrencyCatalog.Default;
    public async Task<int> CountAsync(string client)=>await db.CartItems.CountAsync(x=>x.ClientId==client)+await db.Set<BundleCartItem>().CountAsync(x=>x.ClientId==client);
    public Task<List<CartItem>> ListAsync(string client) => db.CartItems.AsNoTracking().Where(x => x.ClientId == client)
        .Include(x=>x.Product.CurrencyPrices).Include(x => x.Product.Category).Include(x => x.Product.DefaultLicensePlan).OrderBy(x => x.Id).Take(100).ToListAsync();
    public async Task<CartState> StateAsync(string client) => await db.CartStates.AsNoTracking().SingleOrDefaultAsync(x=>x.ClientId==client) ?? new(){ClientId=client};
    public async Task AddAsync(string client, int product, string? currency = null)
    {
        await Currencies.LoadAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        var p=await db.Products.AsNoTracking().Include(x=>x.CurrencyPrices).SingleOrDefaultAsync(x => x.Id == product && !x.IsArchived && !x.Category.IsArchived && !x.DefaultLicensePlan.IsArchived)
            ?? throw new BusinessException("Product not available.");
        var state=await db.CartStates.FindAsync(client);
        string selected=Currencies.Validate(await CountAsync(client)>0?state?.Currency ?? currency ?? "EUR":currency ?? "EUR");
        if(Currencies.Price(p,selected) is null)throw new BusinessException($"{p.Name} has no {selected} price. Choose another currency.");
        if (await db.CartItems.AnyAsync(x => x.ClientId == client && x.ProductId == product)) return;
        await BundleService.AssertNoOverlapAsync(db,client,new[]{product});
        if (await db.CartItems.CountAsync(x => x.ClientId == client) >= 100) throw new BusinessException("Your cart holds up to 100 products.");
        if(state is null) db.CartStates.Add(new(){ClientId=client,Currency=selected});else state.Currency=selected;
        db.CartItems.Add(new() { ClientId = client, ProductId = product });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task RemoveAsync(string client, int product)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.CartItems.Where(x=>x.ClientId==client && x.ProductId==product).ExecuteDeleteAsync();
        if(!await db.CartItems.AnyAsync(x=>x.ClientId==client) && !await db.Set<BundleCartItem>().AnyAsync(x=>x.ClientId==client))await db.CartStates.Where(x=>x.ClientId==client).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.CouponCode,(string?)null));
        await tx.CommitAsync();
    }
    public async Task ClearAsync(string client)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        await db.CartItems.Where(x=>x.ClientId==client).ExecuteDeleteAsync();
        await db.Set<BundleCartItem>().Where(x=>x.ClientId==client).ExecuteDeleteAsync();
        await db.CartStates.Where(x=>x.ClientId==client).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.CouponCode,(string?)null));
        await tx.CommitAsync();
    }
    public async Task CouponAsync(string client, string? code)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        if (code is not null) await new PricingService(db,currencies:Currencies).QuoteAsync(client,couponOverride:CouponService.Normalize(code));
        var state = await db.CartStates.FindAsync(client);
        if (state is null) { state = new() { ClientId = client }; db.CartStates.Add(state); }
        state.CouponCode = code is null ? null : CouponService.Normalize(code);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task SwitchCurrencyAsync(string client,string currency,bool remember=false)
    {
        Currencies.Validate(currency);
        await using var tx=await db.Database.BeginTransactionAsync();
        var state=await db.CartStates.FindAsync(client);
        if(await db.CartItems.AnyAsync(x=>x.ClientId==client) || await db.Set<BundleCartItem>().AnyAsync(x=>x.ClientId==client)) await new PricingService(db,currencies:Currencies).QuoteAsync(client,currency:currency);
        else if(state?.CouponCode is not null)throw new BusinessException("Remove the coupon before changing an empty cart's currency.");
        if(state is null){state=new(){ClientId=client};db.CartStates.Add(state);}
        state.Currency=currency;
        if(remember){var pref=await db.Set<CurrencyPreference>().FindAsync(client);if(pref is null){pref=new(){ClientId=client};db.Add(pref);}pref.Currency=currency;}
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
}
