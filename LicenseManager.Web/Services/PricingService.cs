using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public record PriceLine(Product Product, decimal Price, int? CartItemId);
public record PriceQuote(List<PriceLine> Lines, decimal Discount = 0, string? CouponCode = null, string? CouponSnapshot = null)
{
    public decimal Subtotal => Lines.Sum(x => x.Price);
    public decimal Total => Subtotal - Discount;
}

public class PricingService(AppDbContext db, TimeProvider? clock = null)
{
    public async Task<PriceQuote> QuoteAsync(string client, int? productId = null)
    {
        var products = db.Products.AsNoTracking().Include(x => x.Category).Include(x => x.DefaultLicensePlan);
        var lines = productId.HasValue
            ? (await products.Where(x => x.Id == productId).ToListAsync()).Select(x => new PriceLine(x, Money.Euros(Money.Cents(x.Price)), null)).ToList()
            : await db.CartItems.AsNoTracking().Where(x => x.ClientId == client).OrderBy(x => x.Id).Take(101)
                .Include(x => x.Product.Category).Include(x => x.Product.DefaultLicensePlan)
                .Select(x => new PriceLine(x.Product, x.Product.Price, x.Id)).ToListAsync();
        if (lines.Count is 0 or >100) throw new BusinessException("Choose 1–100 products before checkout.");
        if (lines.Any(x => x.Product.IsArchived || x.Product.Category.IsArchived || x.Product.DefaultLicensePlan.IsArchived))
            throw new BusinessException("A product is no longer available. Remove it from your cart.");
        string? code = productId.HasValue ? null : await db.CartStates.Where(x => x.ClientId == client).Select(x => x.CouponCode).SingleOrDefaultAsync();
        if (code is null) return new(lines);
        var offer = await new CouponService(db, clock ?? TimeProvider.System).EvaluateAsync(client, code,
            lines.Select(x => new CouponLine(x.Product.Id, x.Product.CategoryId, x.Price)));
        return new(lines, offer.Discount, code, offer.Snapshot);
    }
}
