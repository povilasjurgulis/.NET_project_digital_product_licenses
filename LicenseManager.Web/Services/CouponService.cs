using System.Text.Json;
using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public record CouponLine(int ProductId, int CategoryId, decimal Price);
public record CouponOffer(int Id, decimal Discount, string Snapshot);

public class CouponService(AppDbContext db, TimeProvider clock)
{
    public static string Normalize(string code) => code.Trim().ToUpperInvariant();
    public async Task<CouponOffer> EvaluateAsync(string client, string code, IEnumerable<CouponLine> source)
    {
        var c = await db.Set<Coupon>().AsNoTracking().SingleOrDefaultAsync(x => x.Code == Normalize(code))
            ?? throw new BusinessException("Coupon code not found.");
        var now = clock.GetUtcNow().UtcDateTime;
        if (!c.IsActive) throw new BusinessException("This coupon is inactive.");
        if (c.StartsAtUtc > now) throw new BusinessException("This coupon is not valid yet.");
        if (c.EndsAtUtc <= now) throw new BusinessException("This coupon has expired.");
        if (c.GlobalLimit.HasValue && c.UsedCount >= c.GlobalLimit) throw new BusinessException("This coupon has reached its usage limit.");
        if (c.PerClientLimit.HasValue && await db.Set<CouponRedemption>().CountAsync(x => x.CouponId == c.Id && x.ClientId == client) >= c.PerClientLimit)
            throw new BusinessException("You have reached this coupon's usage limit.");
        var lines = source.ToList();
        decimal subtotal = lines.Sum(x => x.Price);
        if (subtotal < c.MinimumTotal) throw new BusinessException($"This coupon requires a minimum of {c.MinimumTotal:N2} EUR.");
        decimal eligible = lines.Where(x => (!c.ProductId.HasValue || x.ProductId == c.ProductId) && (!c.CategoryId.HasValue || x.CategoryId == c.CategoryId)).Sum(x => x.Price);
        if (eligible <= 0) throw new BusinessException("This coupon does not apply to these products.");
        long discount = Math.Min(Money.Cents(eligible), c.Kind == CouponKind.Fixed ? Money.Cents(c.Value) : Money.Cents(eligible * c.Value / 100m));
        string snapshot = JsonSerializer.Serialize(new { c.Id, c.Code, c.Kind, c.Value, c.MinimumTotal, c.GlobalLimit, c.PerClientLimit, c.ProductId, c.CategoryId, c.StartsAtUtc, c.EndsAtUtc });
        return new(c.Id, Money.Euros(discount), snapshot);
    }
    public async Task ConsumeAsync(string client, Order order)
    {
        if (order.CouponCode is null) return;
        var offer = await EvaluateAsync(client, order.CouponCode, order.Items.Select(x => new CouponLine(x.ProductId, x.CategoryId, x.PriceAtTheTime)));
        if (offer.Discount != order.Discount || offer.Snapshot != order.CouponSnapshot)
            throw new BusinessException("Coupon terms changed. Review checkout again before paying.");
        int changed = await db.Set<Coupon>().Where(x => x.Id == offer.Id && x.IsActive && (!x.GlobalLimit.HasValue || x.UsedCount < x.GlobalLimit))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedCount, x => x.UsedCount + 1));
        if (changed != 1) throw new BusinessException("Coupon usage limit reached. Review checkout again.");
        db.Set<CouponRedemption>().Add(new() { CouponId = offer.Id, ClientId = client, OrderId = order.OrderId, CreatedAtUtc = clock.GetUtcNow().UtcDateTime });
    }
}

public class CouponAdminService(AppDbContext db, AuditService audit)
{
    public async Task<CouponList> ListAsync(SearchQuery query)
    {
        var rows = db.Set<Coupon>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Code.Contains(query.Q));
        var items = await rows.OrderByDescending(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        return new(items.Take(query.PageSize).ToList(), query, items.Count > query.PageSize);
    }
    public Task<Coupon?> GetAsync(int id) => db.Set<Coupon>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
    public async Task SaveAsync(int? id, CouponForm f)
    {
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(f, new(f), null, true) ||
            (f.Kind == CouponKind.Percentage && f.Value > 100) || (f.StartsAtUtc.HasValue && f.EndsAtUtc <= f.StartsAtUtc))
            throw new BusinessException("Check the coupon value, dates and limits. Percentages cannot exceed 100.");
        if (f.ProductId.HasValue && !await db.Products.AnyAsync(x => x.Id == f.ProductId)) throw new BusinessException("Product not found.");
        if (f.CategoryId.HasValue && !await db.Categories.AnyAsync(x => x.Id == f.CategoryId)) throw new BusinessException("Category not found.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = id.HasValue ? await db.Set<Coupon>().FindAsync(id.Value) ?? throw new BusinessException("Coupon not found.") : new Coupon();
        string before = JsonSerializer.Serialize(c);
        c.Code = CouponService.Normalize(f.Code); c.Kind = f.Kind; c.Value = Money.Euros(Money.Cents(f.Value)); c.MinimumTotal = Money.Euros(Money.Cents(f.MinimumTotal));
        c.StartsAtUtc = f.StartsAtUtc.HasValue ? DateTime.SpecifyKind(f.StartsAtUtc.Value, DateTimeKind.Utc) : null;
        c.EndsAtUtc = f.EndsAtUtc.HasValue ? DateTime.SpecifyKind(f.EndsAtUtc.Value, DateTimeKind.Utc) : null;
        c.GlobalLimit = f.GlobalLimit; c.PerClientLimit = f.PerClientLimit; c.ProductId = f.ProductId; c.CategoryId = f.CategoryId;
        if (!id.HasValue) db.Add(c);
        await db.SaveChangesAsync();
        audit.Record(id.HasValue ? "Coupon.Edit" : "Coupon.Create", "Coupon", c.Id.ToString(), f.Reason, before, JsonSerializer.Serialize(c));
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task ToggleAsync(int id, bool active, string reason)
    {
        var c = await db.Set<Coupon>().FindAsync(id) ?? throw new BusinessException("Coupon not found.");
        string before = c.IsActive.ToString(); c.IsActive = active;
        audit.Record(active ? "Coupon.Activate" : "Coupon.Deactivate", "Coupon", id.ToString(), reason, before, active.ToString());
        await db.SaveChangesAsync();
    }
}
