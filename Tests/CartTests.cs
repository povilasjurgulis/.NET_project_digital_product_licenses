using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class CartTests
{
    [Fact]
    public async Task Parallel_checkout_with_one_key_creates_one_order()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using(var db=database.Open()) await new CartService(db).AddAsync("client-a",1);
        string key=Guid.NewGuid().ToString("N");using var barrier=new Barrier(2);
        async Task<int?> Create(){await using var db=database.Open();barrier.SignalAndWait();return await new PurchaseService(db).CreateCheckoutAsync("client-a",key);}
        var results=await Task.WhenAll(Task.Run(Create),Task.Run(Create));Assert.Equal(results[0],results[1]);
        await using var verify=database.Open();Assert.Single(await verify.Orders.ToListAsync());
    }
    [Fact]
    public async Task Cart_is_owned_bounded_and_checkout_snapshots_all_rules_and_is_idempotent()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var db = database.Open();
        var cart = new CartService(db);
        await cart.AddAsync("client-a", 1); await cart.AddAsync("client-a", 1); await cart.AddAsync("client-a", 2);
        Assert.Equal(2, (await cart.ListAsync("client-a")).Count);
        Assert.Empty(await cart.ListAsync("client-b"));
        await cart.RemoveAsync("client-b", 1);
        var service = new PurchaseService(db);
        string key = Guid.NewGuid().ToString("N");
        int id = (await service.CreateCheckoutAsync("client-a", key))!.Value;
        Assert.Equal(id, await service.CreateCheckoutAsync("client-a", key));
        var product = await db.Products.Include(x => x.DefaultLicensePlan).SingleAsync(x => x.Id == 1);
        product.Name = "Changed after checkout"; product.Price = 0.01m;
        product.DefaultLicensePlan.DownloadLimit = 99; product.DefaultLicensePlan.ValidityDays = 1;
        await db.SaveChangesAsync();
        await cart.RemoveAsync("client-a", 1); await cart.AddAsync("client-a", 1); // new cart entry must survive the old payment
        Assert.Equal(PurchaseOutcome.Paid, await service.PayAsync("client-a", id));
        Assert.Equal(2, await db.Licenses.CountAsync());
        Assert.All(await db.Licenses.ToListAsync(), x => { Assert.Equal(3, x.DownloadLimit); Assert.Null(x.ExpiresAtUtc); });
        var order = await service.GetOrderAsync("client-a", id);
        Assert.Equal(104m, order!.Total); Assert.Equal("Shake Presets", order.Items[0].ProductName);
        Assert.Single(await cart.ListAsync("client-a"));
        await cart.AddAsync("client-a", 3);
        Assert.Equal(PurchaseOutcome.AlreadyPaid, await service.PayAsync("client-a", id));
        Assert.Equal(2, (await cart.ListAsync("client-a")).Count);
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Cart_http_ignores_client_price_requires_csrf_and_completes_multi_product_purchase()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        using var client = await factory.SignedIn("client-a");
        string html = await client.GetStringAsync("/cart");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/cart/items", new FormUrlEncodedContent(new Dictionary<string,string>{{"productId","1"}}))).StatusCode);
        foreach (string product in new[] {"1","2"})
            await Post(client, "/cart/items", html, ("productId", product), ("price", "0.01"), ("clientId", "client-b"));
        html = await client.GetStringAsync("/checkout");
        string key = Guid.NewGuid().ToString("N");
        var first = await Post(client, "/orders", html, ("checkoutKey", key));
        var repeat = await Post(client, "/orders", html, ("checkoutKey", key));
        Assert.Equal(first.Headers.Location, repeat.Headers.Location);
        await using var db = database.Open();
        var order = await db.Orders.SingleAsync();
        Assert.Equal(104m, (await new PurchaseService(db).GetOrderAsync("client-a", order.OrderId))!.Total);
        await Post(client, $"/Orders/Pay/{order.OrderId}", html);
        Assert.Equal(2, await db.Licenses.CountAsync());
        Assert.Empty(await db.CartItems.ToListAsync());
    }

    [Theory]
    [InlineData("0.005", 1L)]
    [InlineData("12.345", 1235L)]
    [InlineData("99999.99", 9999999L)]
    public void Money_rounds_half_cents_away_from_zero(string value, long expected) =>
        Assert.Equal(expected, Money.Cents(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));
}
