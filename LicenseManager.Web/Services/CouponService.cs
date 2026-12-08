using System.Text.Json;
using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public record CouponLine(int ProductId, int CategoryId, decimal Price);
public record CouponOffer(int Id, decimal Discount, string Snapshot);

public class CouponService(AppDbContext db, TimeProvider clock,CurrencyCatalog? currencies=null)
{
    public static string Normalize(string code) => code.Trim().ToUpperInvariant();
    public async Task<CouponOffer> EvaluateAsync(string client, string code, IEnumerable<CouponLine> source, string currency = "EUR")
    {
        (currencies??CurrencyCatalog.Default).Validate(currency);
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
        if(c.Kind==CouponKind.Fixed && c.Currency!=currency) throw new BusinessException($"This coupon is only valid in {c.Currency}.");
        if(c.MinimumTotal>0 && c.MinimumCurrency!=currency) throw new BusinessException($"This coupon's minimum spend is defined in {c.MinimumCurrency}. Choose that currency or remove the coupon.");
        if (subtotal < c.MinimumTotal) throw new BusinessException($"This coupon requires a minimum of {c.MinimumTotal:N2} {c.MinimumCurrency}.");
        decimal eligible = lines.Where(x => (!c.ProductId.HasValue || x.ProductId == c.ProductId) && (!c.CategoryId.HasValue || x.CategoryId == c.CategoryId)).Sum(x => x.Price);
        if (eligible <= 0) throw new BusinessException("This coupon does not apply to these products.");
        long discount = Math.Min(Money.Cents(eligible), c.Kind == CouponKind.Fixed ? Money.Cents(c.Value) : Money.Cents(eligible * c.Value / 100m));
        string snapshot = JsonSerializer.Serialize(new { c.Id, c.Code, c.Kind, c.Value, c.MinimumTotal, c.GlobalLimit, c.PerClientLimit, c.ProductId, c.CategoryId, c.StartsAtUtc, c.EndsAtUtc });
        if(currency != "EUR") snapshot += "|"+currency;
        if(c.Currency!="EUR" || c.MinimumCurrency!="EUR") snapshot += "|"+c.Currency+"|"+c.MinimumCurrency;
        return new(c.Id, Money.Euros(discount), snapshot);
    }
    public async Task ConsumeAsync(string client, Order order)
    {
        if (order.CouponCode is null) return;
        var offer = await EvaluateAsync(client, order.CouponCode, order.Items.Select(x => new CouponLine(x.ProductId, x.CategoryId, x.PriceAtTheTime)),order.Currency);
        if (offer.Discount != order.Discount || offer.Snapshot != order.CouponSnapshot)
            throw new BusinessException("Coupon terms changed. Review checkout again before paying.");
        int changed = await db.Set<Coupon>().Where(x => x.Id == offer.Id && x.IsActive && (!x.GlobalLimit.HasValue || x.UsedCount < x.GlobalLimit))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedCount, x => x.UsedCount + 1));
        if (changed != 1) throw new BusinessException("Coupon usage limit reached. Review checkout again.");
        db.Set<CouponRedemption>().Add(new() { CouponId = offer.Id, ClientId = client, OrderId = order.OrderId, CreatedAtUtc = clock.GetUtcNow().UtcDateTime });
    }
}

public class CouponAdminService(AppDbContext db, AuditService audit, CurrencyCatalog? currencies=null, TimeProvider? clock=null)
{
    public async Task FillChoicesAsync(CouponForm form)
    {
        form.Products=await db.Products.AsNoTracking().Where(x=>!x.IsArchived || x.Id==form.ProductId).OrderBy(x=>x.Name).Take(100).ToListAsync();
        if(form.ProductId.HasValue && !form.Products.Any(x=>x.Id==form.ProductId) && await db.Products.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==form.ProductId) is {} p)form.Products.Add(p);
        form.Categories=await db.Categories.AsNoTracking().Where(x=>!x.IsArchived || x.Id==form.CategoryId).OrderBy(x=>x.Name).Take(100).ToListAsync();
        if(form.CategoryId.HasValue && !form.Categories.Any(x=>x.Id==form.CategoryId) && await db.Categories.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==form.CategoryId) is {} c)form.Categories.Add(c);
    }
    private static DateTime ToUtc(DateTime local,string zone)
    {
        if(zone is not ("UTC" or "Europe/Vilnius" or "Europe/London" or "America/New_York"))throw new BusinessException("Choose a listed time zone.");
        var timeZone=TimeZoneInfo.FindSystemTimeZoneById(zone);local=DateTime.SpecifyKind(local,DateTimeKind.Unspecified);
        if(timeZone.IsInvalidTime(local)||timeZone.IsAmbiguousTime(local))throw new BusinessException("This time is skipped or occurs twice because of daylight saving. Enter an unambiguous time or use UTC.");
        return TimeZoneInfo.ConvertTimeToUtc(local,timeZone);
    }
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
        var catalog=currencies ?? CurrencyCatalog.Default;
        catalog.Validate(f.Currency);catalog.Validate(f.MinimumCurrency);catalog.Minor(f.Value);catalog.Minor(f.MinimumTotal);
        if(f.Kind==CouponKind.Percentage && f.Value>100)throw new BusinessException("Enter a discount percentage from 0.01 to 100."){Field=nameof(f.Value)};
        if(f.Kind==CouponKind.Fixed && f.MinimumTotal>0 && f.MinimumCurrency!=f.Currency)
            throw new BusinessException("The minimum spend must use the fixed discount's currency."){Field=nameof(f.MinimumCurrency)};
        if(f.Scope=="All" && (f.ProductId.HasValue||f.CategoryId.HasValue) || f.Scope=="Product" && (!f.ProductId.HasValue||f.CategoryId.HasValue) || f.Scope=="Category" && (!f.CategoryId.HasValue||f.ProductId.HasValue))
            throw new BusinessException("Select the product or category for the chosen scope, and clear the other restriction."){Field=nameof(f.Scope)};
        if(f.UseLimitChoices)
        {
            if(!f.GlobalUnlimited && !f.GlobalLimit.HasValue || !f.ClientUnlimited && !f.PerClientLimit.HasValue)throw new BusinessException("Enter a positive usage limit or choose Unlimited.");
            if(f.GlobalUnlimited)f.GlobalLimit=null;if(f.ClientUnlimited)f.PerClientLimit=null;
        }
        if(f.UseScheduleFields)
        {
            if(!f.StartNow && !f.StartsAtLocal.HasValue || !f.NoExpiry && !f.EndsAtLocal.HasValue)throw new BusinessException("Enter the selected schedule dates.");
            f.StartsAtUtc=f.StartNow?null:ToUtc(f.StartsAtLocal!.Value,f.ScheduleTimezone);
            f.EndsAtUtc=f.NoExpiry?null:ToUtc(f.EndsAtLocal!.Value,f.ScheduleTimezone);
            if(f.EndsAtUtc.HasValue && f.EndsAtUtc<=(f.StartsAtUtc??(clock??TimeProvider.System).GetUtcNow().UtcDateTime))throw new BusinessException("The end must be after the start."){Field=nameof(f.EndsAtLocal)};
        }
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(f, new(f), null, true) ||
            (f.Kind == CouponKind.Percentage && f.Value > 100) || (f.StartsAtUtc.HasValue && f.EndsAtUtc <= f.StartsAtUtc))
            throw new BusinessException("Check the coupon value, dates and limits. Percentages cannot exceed 100.");
        if (f.ProductId.HasValue && !await db.Products.AnyAsync(x => x.Id == f.ProductId)) throw new BusinessException("Product not found.");
        if (f.CategoryId.HasValue && !await db.Categories.AnyAsync(x => x.Id == f.CategoryId)) throw new BusinessException("Category not found.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var c = id.HasValue ? await db.Set<Coupon>().FindAsync(id.Value) ?? throw new BusinessException("Coupon not found.") : new Coupon();
        string before = JsonSerializer.Serialize(c);
        c.Currency=f.Currency;c.MinimumCurrency=f.MinimumCurrency;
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
