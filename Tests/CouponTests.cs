using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Net;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class CouponTests
{
    [Fact]
    public async Task Admin_coupon_forms_post_to_real_routes_and_edits_do_not_change_paid_totals()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var admin=await factory.SignedIn("client-b",true);using var client=await factory.SignedIn("client-a");
        string form=await admin.GetStringAsync("/admin/coupons/create");Assert.Contains("action=\"/admin/coupons\"",form);
        var result=await Post(admin,"/admin/coupons",form,("Code","last"),("Kind","Fixed"),("Value","5.00"),("Reason","Test creation"));
        Assert.Equal(HttpStatusCode.Redirect,result.StatusCode);
        int id;int order;await using(var db=database.Open()){id=(await db.Set<Coupon>().SingleAsync()).Id;order=await Pending(db,"client-a");await new PurchaseService(db).PayAsync("client-a",order);}
        string edit=await admin.GetStringAsync($"/admin/coupons/{id}/edit");
        await Post(admin,$"/admin/coupons/{id}/edit",edit,("Code","LAST"),("Kind","Percentage"),("Value","50"),("Reason","Changed terms"));
        await using var verify=database.Open();Assert.Equal(42m,(await new PurchaseService(verify).GetOrderAsync("client-a",order))!.Total);
        await Post(admin,$"/admin/coupons/{id}/deactivate",edit,("reason","Disabled"));
        Assert.Equal(HttpStatusCode.Redirect,(await Post(client,$"/admin/coupons/{id}/activate",await client.GetStringAsync("/cart"),("reason","Forbidden"))).StatusCode);
    }
    [Fact]
    public async Task Per_customer_limit_and_category_scope_are_rechecked_before_payment()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();
        db.Add(new Coupon{Code="LAST",Kind=CouponKind.Percentage,Value=10m,PerClientLimit=1,CategoryId=1});await db.SaveChangesAsync();
        int first=await Pending(db,"client-a");int second=await Pending(db,"client-a");
        Assert.Equal(PurchaseOutcome.Paid,await new PurchaseService(db).PayAsync("client-a",first));
        Assert.Null((await db.CartStates.SingleAsync(x=>x.ClientId=="client-a")).CouponCode);
        Assert.Equal(PurchaseOutcome.CouponUnavailable,await new PurchaseService(db).PayAsync("client-a",second));
        int other=await Pending(db,"client-b");Assert.Equal(PurchaseOutcome.Paid,await new PurchaseService(db).PayAsync("client-b",other));
        Assert.Equal(2,await db.Set<CouponRedemption>().CountAsync());
        await Assert.ThrowsAsync<BusinessException>(()=>new CouponService(db,TimeProvider.System).EvaluateAsync("new-client","LAST",[new(1,99,47m)]));
    }
    [Fact]
    public async Task Coupons_round_eligible_lines_cap_discount_and_enforce_rules()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var db = database.Open();
        var coupon = new Coupon { Code="SAVE", Kind=CouponKind.Percentage, Value=12.5m, ProductId=1, MinimumTotal=1m, PerClientLimit=1 };
        db.Add(coupon); await db.SaveChangesAsync();
        var service = new CouponService(db, TimeProvider.System);
        CouponLine[] lines = [new(1,1,1m),new(2,1,100m)];
        Assert.Equal(0.13m, (await service.EvaluateAsync("client-a"," save ",lines)).Discount);
        coupon.Kind=CouponKind.Fixed; coupon.Value=999m; await db.SaveChangesAsync();
        Assert.Equal(1m, (await service.EvaluateAsync("client-a","SAVE",lines)).Discount);
        await Assert.ThrowsAsync<BusinessException>(() => service.EvaluateAsync("client-a","SAVE",[new(2,1,100m)]));
        coupon.IsActive=false; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessException>(() => service.EvaluateAsync("client-a","SAVE",lines));
        coupon.IsActive=true; coupon.StartsAtUtc=DateTime.UtcNow.AddDays(1); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessException>(() => service.EvaluateAsync("client-a","SAVE",lines));
        coupon.StartsAtUtc=null; coupon.EndsAtUtc=DateTime.UtcNow.AddDays(-1); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessException>(() => service.EvaluateAsync("client-a","SAVE",lines));
        coupon.EndsAtUtc=null; coupon.MinimumTotal=200m; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessException>(() => service.EvaluateAsync("client-a","SAVE",lines));
    }

    [Fact]
    public async Task Last_coupon_use_has_one_atomic_winner_repeat_does_not_consume_again()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        int first, second;
        await using (var seed = database.Open())
        {
            seed.Add(new Coupon { Code="LAST", Kind=CouponKind.Fixed, Value=5m, GlobalLimit=1, PerClientLimit=1 }); await seed.SaveChangesAsync();
            first = await Pending(seed,"client-a"); second = await Pending(seed,"client-b");
        }
        using var barrier = new Barrier(2);
        async Task<PurchaseOutcome> Pay(string client,int id)
        {
            await using var db=database.Open(); barrier.SignalAndWait();
            return await new PurchaseService(db).PayAsync(client,id);
        }
        var results=await Task.WhenAll(Task.Run(()=>Pay("client-a",first)),Task.Run(()=>Pay("client-b",second)));
        Assert.Single(results,x=>x==PurchaseOutcome.Paid); Assert.Single(results,x=>x==PurchaseOutcome.CouponUnavailable);
        await using var verify=database.Open();
        Assert.Equal(1,(await verify.Set<Coupon>().SingleAsync()).UsedCount);
        Assert.Single(await verify.Set<CouponRedemption>().ToListAsync()); Assert.Single(await verify.Licenses.ToListAsync());
        int winner = results[0]==PurchaseOutcome.Paid ? first : second; string owner = winner==first ? "client-a" : "client-b";
        Assert.Equal(PurchaseOutcome.AlreadyPaid,await new PurchaseService(verify).PayAsync(owner,winner));
        Assert.Equal(1,(await verify.Set<Coupon>().SingleAsync()).UsedCount);
    }
    [Fact]
    public async Task Changed_coupon_keeps_pending_offer_and_failure_rolls_back_usage_with_payment()
    {
        await using var database=await PurchaseDatabase.CreateAsync(); await using var db=database.Open();
        var c=new Coupon {Code="LAST",Kind=CouponKind.Fixed,Value=5m}; db.Add(c);await db.SaveChangesAsync();
        int id=await Pending(db,"client-a");
        c.Value=6m; await db.SaveChangesAsync();
        Assert.Equal(PurchaseOutcome.CouponUnavailable,await new PurchaseService(db).PayAsync("client-a",id));
        Assert.Equal(42m,(await new PurchaseService(db).GetOrderAsync("client-a",id))!.Total);
        c=await db.Set<Coupon>().SingleAsync();c.Value=5m;await db.SaveChangesAsync();
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailLicense BEFORE INSERT ON Licenses BEGIN SELECT RAISE(ABORT, 'test failure'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(()=>new PurchaseService(db).PayAsync("client-a",id));
        await using var verify=database.Open();
        Assert.Equal(0,(await verify.Set<Coupon>().SingleAsync()).UsedCount); Assert.Empty(await verify.Set<CouponRedemption>().ToListAsync());
        Assert.Equal(OrderPaymentStatus.Pending,(await verify.Orders.SingleAsync()).PaymentStatus);
    }
    private static async Task<int> Pending(AppDbContext db,string client)
    {
        var cart=new CartService(db); await cart.AddAsync(client,1); await cart.CouponAsync(client,"LAST");
        return (await new PurchaseService(db).CreateCheckoutAsync(client,Guid.NewGuid().ToString("N")))!.Value;
    }

    [Fact]
    public async Task Money_migration_preserves_edited_seed_and_order_prices()
    {
        string path=Path.Combine(Path.GetTempPath(),$"money-migration-{Guid.NewGuid():N}.db");
        try
        {
            await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options);
            var migrator=db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261207194111_AddControlledDownloads");
            await db.Database.ExecuteSqlRawAsync("UPDATE Products SET Price='12.34', Name='Preserved name' WHERE Id=1;");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO AspNetUsers (Id,UserName,NormalizedUserName,EmailConfirmed,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount) VALUES ('old','old','OLD',0,0,0,0,0);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Orders (ClientId,OrderCreationDate,PaymentStatus,Origin) VALUES ('old','2026-01-01',0,0);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO OrderItems (OrderId,ProductId,PriceAtTheTime) VALUES (1,1,'7.89');");
            await migrator.MigrateAsync();
            Assert.Equal(12.34m,(await db.Products.SingleAsync(x=>x.Id==1)).Price);
            var item=await db.OrderItems.SingleAsync(); Assert.Equal(7.89m,item.PriceAtTheTime); Assert.Equal("Preserved name",item.ProductName); Assert.Equal(3,item.DownloadLimit);
            Assert.False(db.Database.HasPendingModelChanges());
        }
        finally { File.Delete(path); }
    }
}
