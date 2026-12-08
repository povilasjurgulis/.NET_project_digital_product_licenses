using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class BundleTests
{
    private static BundleForm Form(string name="Creative pair")=>new(){Name=name,ProductIds=[1,2],Prices=[new(){Currency="EUR",Amount=10.01m},new(){Currency="USD",Amount=12.01m},new(){Currency="GBP"}],Reason="Create a test bundle"};
    [Fact]
    public async Task Bundle_allocates_exact_cents_discounts_issues_licenses_and_preserves_snapshots()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var admin=await factory.SignedIn("client-b",true);var html=await admin.GetStringAsync("/admin/bundles/create");
        Assert.DoesNotContain("Product ID",html);
        var response=await Post(admin,"/admin/bundles/create",html,("Name","Creative pair"),("ProductIds","1"),("ProductIds","2"),("Prices[0].Currency","EUR"),("Prices[0].Amount","10.01"),("Prices[1].Currency","USD"),("Prices[1].Amount","12.01"),("Prices[2].Currency","GBP"),("Reason","Demo bundle"));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        using var scope=factory.Services.CreateScope();var services=scope.ServiceProvider;var db=services.GetRequiredService<AppDbContext>();
        services.GetRequiredService<Microsoft.AspNetCore.Http.IHttpContextAccessor>().HttpContext=new Microsoft.AspNetCore.Http.DefaultHttpContext{User=new(new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier,"client-b")}))};
        var bundles=services.GetRequiredService<BundleService>();var cart=services.GetRequiredService<CartService>();int id=(await db.Set<ProductBundle>().SingleAsync()).Id;
        await bundles.AddAsync("client-a",id,"EUR");await bundles.AddAsync("client-a",id,"EUR");Assert.Equal(1,await cart.CountAsync("client-a"));
        var quote=await services.GetRequiredService<PricingService>().QuoteAsync("client-a");Assert.Equal(10.01m,quote.Subtotal);Assert.Equal(new[]{5.01m,5.00m},quote.Lines.Select(x=>x.Price));
        db.Add(new Coupon{Code="BUNDLE20",Value=20,Kind=CouponKind.Percentage});await db.SaveChangesAsync();await cart.CouponAsync("client-a","BUNDLE20");
        quote=await services.GetRequiredService<PricingService>().QuoteAsync("client-a");Assert.Equal(8.01m,quote.Total);
        var purchases=services.GetRequiredService<IPurchaseService>();int order=(await purchases.CreateCheckoutAsync("client-a",Guid.NewGuid().ToString("N"),expectedFingerprint:quote.Fingerprint))!.Value;
        // Bundle edits and repricing never alter an existing order's component/name/money snapshots.
        var saved=await bundles.GetAsync(id,true);var edit=Form("New bundle name");edit.Revision=saved!.Revision;edit.ProductIds=[1,3];edit.Prices[0].Amount=99;await bundles.SaveAsync(id,edit);
        Assert.Equal(PurchaseOutcome.Paid,await purchases.PayAsync("client-a",order));Assert.Equal(PurchaseOutcome.AlreadyPaid,await purchases.PayAsync("client-a",order));
        var lines=await db.OrderItems.Where(x=>x.OrderId==order).OrderBy(x=>x.ProductId).ToListAsync();Assert.Equal(new[]{1,2},lines.Select(x=>x.ProductId));Assert.All(lines,x=>Assert.Equal("Creative pair",x.BundleNameSnapshot));Assert.Equal(1001,lines[0].BundleTotalMinorSnapshot);
        Assert.Equal(2,await db.Licenses.CountAsync());Assert.Equal(0,await cart.CountAsync("client-a"));Assert.Equal("EUR",(await db.Orders.SingleAsync()).Currency);Assert.Equal(8.01m,(await purchases.GetOrderAsync("client-a",order))!.Total);
        Assert.Null(await purchases.GetOrderAsync("client-b",order));
    }
    [Fact]
    public async Task Overlaps_missing_prices_changed_checkout_and_atomic_rollback_are_enforced()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var admin=await factory.SignedIn("client-b",true);using var scope=factory.Services.CreateScope();
        var services=scope.ServiceProvider;var db=services.GetRequiredService<AppDbContext>();var bundles=services.GetRequiredService<BundleService>();
        // Audit actor is server-side; HTTP-scoped accessor is intentionally set for this direct admin service test.
        services.GetRequiredService<Microsoft.AspNetCore.Http.IHttpContextAccessor>().HttpContext=new Microsoft.AspNetCore.Http.DefaultHttpContext{User=new(new System.Security.Claims.ClaimsIdentity(new[]{new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier,"client-b")}))};
        int first=await bundles.SaveAsync(null,Form());var secondForm=Form("Second pair");secondForm.ProductIds=[2,3];int second=await bundles.SaveAsync(null,secondForm);
        var cart=services.GetRequiredService<CartService>();await bundles.AddAsync("client-a",first,"EUR");
        await Assert.ThrowsAsync<BusinessException>(()=>cart.AddAsync("client-a",1));await Assert.ThrowsAsync<BusinessException>(()=>bundles.AddAsync("client-a",second,"EUR"));
        await Assert.ThrowsAsync<BusinessException>(()=>cart.SwitchCurrencyAsync("client-a","GBP"));Assert.Equal("EUR",(await cart.StateAsync("client-a")).Currency);
        await cart.SwitchCurrencyAsync("client-a","USD");Assert.Equal(12.01m,(await services.GetRequiredService<PricingService>().QuoteAsync("client-a")).Total);
        var quote=await services.GetRequiredService<PricingService>().QuoteAsync("client-a");
        await db.Set<BundlePrice>().Where(x=>x.ProductBundleId==first&&x.Currency=="USD").ExecuteUpdateAsync(s=>s.SetProperty(x=>x.AmountMinor,1300));
        await Assert.ThrowsAsync<BusinessException>(()=>services.GetRequiredService<IPurchaseService>().CreateCheckoutAsync("client-a",Guid.NewGuid().ToString("N"),expectedFingerprint:quote.Fingerprint));Assert.Empty(await db.Orders.ToListAsync());
        await bundles.RemoveAsync("client-a",first);await cart.SwitchCurrencyAsync("client-a","EUR");await cart.AddAsync("client-a",2);await Assert.ThrowsAsync<BusinessException>(()=>bundles.AddAsync("client-a",first,"USD"));
        Assert.Equal(1,await cart.CountAsync("client-a"));
        await cart.ClearAsync("client-a");await bundles.AddAsync("client-a",first,"USD");await cart.ClearAsync("client-a");Assert.Equal(0,await cart.CountAsync("client-a"));
        await Assert.ThrowsAsync<BusinessException>(()=>bundles.ArchiveAsync(first,"",true));db.ChangeTracker.Clear();Assert.False((await bundles.GetAsync(first,true))!.IsArchived);
        await bundles.ArchiveAsync(first,"Archive demo",true);Assert.Null(await bundles.GetAsync(first));
    }
    [Fact]
    public async Task Bundle_payment_failure_rolls_back_coupon_licenses_notifications_and_cart_removal()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        int order;
        await using(var db=database.Open()){
            var bundle=new ProductBundle{Name="Rollback pair",Components=[new(){ProductId=1},new(){ProductId=2}],Prices=[new(){Currency="EUR",AmountMinor=1001}]};db.Add(bundle);db.Add(new Coupon{Code="PAIR",Kind=CouponKind.Percentage,Value=20});await db.SaveChangesAsync();
            db.Add(new BundleCartItem{ClientId="client-a",ProductBundleId=bundle.Id});db.CartStates.Add(new(){ClientId="client-a",CouponCode="PAIR"});await db.SaveChangesAsync();
            order=(await new PurchaseService(db).CreateCheckoutAsync("client-a",Guid.NewGuid().ToString("N")))!.Value;
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailBundleLicense BEFORE INSERT ON Licenses WHEN NEW.ProductId=2 BEGIN SELECT RAISE(ABORT,'test failure'); END;");
        }
        await using(var db=database.Open())await Assert.ThrowsAsync<DbUpdateException>(()=>new PurchaseService(db).PayAsync("client-a",order));
        await using(var db=database.Open()){
            Assert.Empty(await db.Licenses.ToListAsync());Assert.Empty(await db.Notifications.ToListAsync());Assert.Empty(await db.Set<CouponRedemption>().ToListAsync());Assert.Equal(0,(await db.Set<Coupon>().SingleAsync()).UsedCount);
            Assert.Single(await db.Set<BundleCartItem>().ToListAsync());Assert.Equal(OrderPaymentStatus.Pending,(await db.Orders.SingleAsync()).PaymentStatus);
            await db.Database.ExecuteSqlRawAsync("DROP TRIGGER FailBundleLicense;");Assert.Equal(PurchaseOutcome.Paid,await new PurchaseService(db).PayAsync("client-a",order));
        }
    }
    [Fact]
    public async Task Bundle_customer_and_admin_routes_keep_authentication_and_csrf()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var anon=factory.Anonymous();
        Assert.Equal(HttpStatusCode.OK,(await anon.GetAsync("/bundles")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect,(await anon.PostAsync("/cart/bundles/1",new FormUrlEncodedContent([]))).StatusCode);
        using var customer=await factory.SignedIn("client-a");Assert.Equal(HttpStatusCode.Redirect,(await customer.GetAsync("/admin/bundles")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await customer.PostAsync("/cart/bundles/1",new FormUrlEncodedContent([]))).StatusCode);
    }
}
