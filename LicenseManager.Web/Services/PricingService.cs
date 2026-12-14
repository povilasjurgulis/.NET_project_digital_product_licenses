using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public record PriceLine(Product Product, decimal Price, int? CartItemId, BundleLineSnapshot? Bundle=null,string? PriceProvenance=null);
public record PriceQuote(List<PriceLine> Lines, decimal Discount = 0, string? CouponCode = null, string? CouponSnapshot = null,
    string Currency = "EUR", string? CouponError = null)
{
    public decimal Subtotal => Lines.Sum(x => x.Price);
    public decimal Total => Math.Max(0, Subtotal - Discount);
    public string Fingerprint => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {
        Currency, Discount, CouponCode, CouponSnapshot, Lines = Lines.Select(x=>new {x.Product.Id,x.Price,x.CartItemId,x.Bundle,x.Product.Name,
            x.Product.CategoryId,PlanName=x.Product.DefaultLicensePlan.Name,x.Product.DefaultLicensePlan.DownloadLimit,x.Product.DefaultLicensePlan.ValidityDays})
    })));
}

public class PricingService(AppDbContext db, TimeProvider? clock = null, CurrencyCatalog? currencies = null)
{
    private CurrencyCatalog Currencies => currencies ?? CurrencyCatalog.Default;
    public async Task<PriceQuote> QuoteAsync(string client, int? productId = null, string? currency = null, string? couponOverride = null, bool allowInvalidCoupon = false)
    {
        await Currencies.LoadAsync();
        currency = Currencies.Validate(currency ?? await db.CartStates.Where(x=>x.ClientId==client).Select(x=>x.Currency).SingleOrDefaultAsync() ?? "EUR");
        var products = db.Products.AsNoTracking().Include(x=>x.CurrencyPrices).Include(x => x.Category).Include(x => x.DefaultLicensePlan);
        var source = productId.HasValue
            ? (await products.Where(x => x.Id == productId).ToListAsync()).Select(x => (Product:x, Id:(int?)null)).ToList()
            : (await db.CartItems.AsNoTracking().Where(x => x.ClientId == client).OrderBy(x => x.Id).Take(101)
                .Include(x=>x.Product.CurrencyPrices).Include(x => x.Product.Category).Include(x => x.Product.DefaultLicensePlan).ToListAsync())
                .Select(x=>(x.Product,Id:(int?)x.Id)).ToList();
        var bundles=productId.HasValue?new List<BundleCartItem>():await BundleService.CartAsync(db,client);
        if (source.Count+bundles.Count is 0 or >100) throw new BusinessException("Choose 1–100 products before checkout.");
        if (source.Any(x => x.Product.IsArchived || x.Product.Category.IsArchived || x.Product.DefaultLicensePlan.IsArchived))
            throw new BusinessException("A product is no longer available. Remove it from your cart.");
        var lines = new List<PriceLine>();
        foreach(var entry in source)
        {
            var resolved=Currencies.Resolve(entry.Product,currency);
            decimal price = resolved.AmountMinor is long amount?Money.Euros(amount):throw new BusinessException($"{entry.Product.Name}: {resolved.Reason} Choose another currency or remove it from your cart.");
            lines.Add(new(entry.Product,price,entry.Id,PriceProvenance:resolved.Provenance));
        }
        foreach(var bundle in bundles)lines.AddRange(BundleService.Expand(bundle,currency,Currencies.Resolve(bundle.Bundle.Prices,currency)));
        if(lines.Count>100)throw new BusinessException("Your cart holds up to 100 included products.");
        if(lines.Select(x=>x.Product.Id).Distinct().Count()!=lines.Count)throw new BusinessException("Your cart contains overlapping products. Remove an overlapping bundle or product before checkout.");
        string? code = couponOverride ?? (productId.HasValue ? null : await db.CartStates.Where(x => x.ClientId == client).Select(x => x.CouponCode).SingleOrDefaultAsync());
        if (code is null) return new(lines,Currency:currency);
        try
        {
            var offer = await new CouponService(db, clock ?? TimeProvider.System,Currencies).EvaluateAsync(client, code,
                lines.Select(x => new CouponLine(x.Product.Id, x.Product.CategoryId, x.Price)),currency);
            return new(lines, offer.Discount, code, offer.Snapshot,currency);
        }
        catch(BusinessException ex) when(allowInvalidCoupon) { return new(lines,CouponCode:code,Currency:currency,CouponError:ex.Message); }
    }
}
