using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class CartService(AppDbContext db)
{
    public Task<List<CartItem>> ListAsync(string client) => db.CartItems.AsNoTracking().Where(x => x.ClientId == client)
        .Include(x => x.Product.Category).Include(x => x.Product.DefaultLicensePlan).OrderBy(x => x.Id).Take(100).ToListAsync();

    public async Task AddAsync(string client, int product)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await db.Products.AnyAsync(x => x.Id == product && !x.IsArchived && !x.Category.IsArchived && !x.DefaultLicensePlan.IsArchived))
            throw new BusinessException("Product not available.");
        if (await db.CartItems.AnyAsync(x => x.ClientId == client && x.ProductId == product)) return;
        if (await db.CartItems.CountAsync(x => x.ClientId == client) >= 100) throw new BusinessException("Your cart holds up to 100 products.");
        db.CartItems.Add(new() { ClientId = client, ProductId = product });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public Task RemoveAsync(string client, int product) => db.CartItems.Where(x => x.ClientId == client && x.ProductId == product).ExecuteDeleteAsync();

    public async Task CouponAsync(string client, string? code)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        if (code is not null)
        {
            var lines = await ListAsync(client);
            await new CouponService(db, TimeProvider.System).EvaluateAsync(client, code, lines.Select(x => new CouponLine(x.ProductId, x.Product.CategoryId, x.Product.Price)));
        }
        var state = await db.CartStates.FindAsync(client);
        if (state is null) { state = new() { ClientId = client }; db.CartStates.Add(state); }
        state.CouponCode = code is null ? null : CouponService.Normalize(code);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}
