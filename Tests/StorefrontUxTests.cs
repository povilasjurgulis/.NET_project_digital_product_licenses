using System.Net;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class StorefrontUxTests
{
    [Fact]
    public async Task Currency_is_compact_commerce_only_and_selected_USD_is_authoritative()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using(var db=database.Open()){db.Add(new ProductPrice{ProductId=1,Currency="USD",AmountMinor=6321});await db.SaveChangesAsync();}
        await using var factory=new PurchaseWebFactory(database);using var client=await factory.SignedIn("client-a",true);
        foreach(string url in new[]{"/","/Home/Privacy","/admin/products","/Identity/Account/Manage"})Assert.DoesNotContain("id=\"storeCurrency\"",await client.GetStringAsync(url));
        string store=await client.GetStringAsync("/Products");Assert.Contains("data-currency-select",store);Assert.DoesNotContain(">Set currency<",store);
        await Post(client,"/currency",store,("currency","USD"),("returnUrl","/Products"));
        store=await client.GetStringAsync("/Products");Assert.Contains("63.21 USD",store);Assert.Contains("value=\"USD\" selected=\"selected\"",store);
        Assert.Contains("63.21 USD",await client.GetStringAsync("/products/1"));
        await using var verify=database.Open();Assert.Equal("USD",(await verify.CartStates.SingleAsync()).Currency);
    }
    [Fact]
    public async Task Checkout_review_is_owner_bound_required_and_rechecked_after_currency_switch()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using(var db=database.Open()){db.Add(new ProductPrice{ProductId=1,Currency="USD",AmountMinor=6000});await db.SaveChangesAsync();await new CartService(db).AddAsync("client-a",1);await new CartService(db).AddAsync("client-b",1);}
        await using var factory=new PurchaseWebFactory(database);using var a=await factory.SignedIn("client-a");using var b=await factory.SignedIn("client-b");
        string quoted=await a.GetStringAsync("/checkout");await Post(a,"/currency",quoted,("currency","USD"),("returnUrl","/cart"));
        var changed=await Post(a,"/orders",quoted,("checkoutKey",Guid.NewGuid().ToString("N")));
        Assert.Equal(HttpStatusCode.OK,changed.StatusCode);Assert.Contains("60.00 USD",await changed.Content.ReadAsStringAsync());
        string other=await b.GetStringAsync("/checkout");string token=System.Text.RegularExpressions.Regex.Match(quoted,"name=\"reviewToken\" value=\"([^\"]+)\"").Groups[1].Value;Assert.NotEmpty(token);
        Assert.Equal(HttpStatusCode.OK,(await Post(b,"/orders",other,("checkoutKey",Guid.NewGuid().ToString("N")),("reviewToken",WebUtility.HtmlDecode(token)))).StatusCode);
        Assert.Equal(HttpStatusCode.OK,(await Post(b,"/orders",other,("checkoutKey",Guid.NewGuid().ToString("N")),("reviewToken",""))).StatusCode);
        await using var verify=database.Open();Assert.Empty(await verify.Orders.ToListAsync());
    }
    [Fact]
    public async Task Cart_navigation_count_totals_coupon_errors_and_clear_use_authoritative_state()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using(var db=database.Open()){db.Add(new Coupon{Code="SAVE",Kind=CouponKind.Percentage,Value=10});await db.SaveChangesAsync();}
        await using var factory=new PurchaseWebFactory(database);using var client=await factory.SignedIn("client-a");
        string page=await client.GetStringAsync("/Products");await Post(client,"/cart/items",page,("productId","1"));await Post(client,"/cart/items",page,("productId","2"));
        string cart=await client.GetStringAsync("/cart");Assert.Contains("aria-label=\"2 items in cart\"",cart);Assert.Contains("104.00 EUR",cart);Assert.DoesNotContain("Remove coupon</button>",cart);
        await Post(client,"/cart/coupon",cart,("code","INVALID"));cart=await client.GetStringAsync("/cart");Assert.Contains("id=\"couponError\"",cart);Assert.Contains("Coupon code not found.",cart);
        await Post(client,"/cart/coupon",cart,("code","SAVE"));cart=await client.GetStringAsync("/cart");Assert.Contains("93.60 EUR",cart);Assert.Contains("10.40 EUR",cart);Assert.Contains("Remove coupon",cart);
        Assert.Contains("93.60 EUR",await client.GetStringAsync("/checkout"));await Post(client,"/cart/coupon/remove",cart);
        cart=await client.GetStringAsync("/cart");Assert.Contains("104.00 EUR",cart);await Post(client,"/cart/items/2/remove",cart);cart=await client.GetStringAsync("/cart");Assert.Contains("aria-label=\"1 item in cart\"",cart);
        await Post(client,"/cart/clear",cart);cart=await client.GetStringAsync("/cart");Assert.Contains("aria-label=\"0 items in cart\"",cart);Assert.Contains("Your cart is empty",cart);
    }

    [Fact]
    public async Task Currency_migration_preserves_existing_EUR_and_backfills_customer_activity_without_exposing_old_audit_notes()
    {
        string path=Path.Combine(Path.GetTempPath(),$"currency-migration-{Guid.NewGuid():N}.db");
        try
        {
            await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options);
            var migrator=Microsoft.EntityFrameworkCore.Infrastructure.AccessorExtensions.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>(db);
            await migrator.MigrateAsync("20261207224445_AddReviews");
            await db.Database.ExecuteSqlRawAsync("UPDATE Products SET Price=1234 WHERE Id=1;");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO AspNetUsers (Id,EmailConfirmed,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount) VALUES ('old',0,0,0,0,0);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Orders (ClientId,OrderCreationDate,PaymentStatus,Origin,Discount) VALUES ('old','2026-01-01',0,0,0);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO OrderItems (OrderId,ProductId,PriceAtTheTime,ProductName,PlanName,DownloadLimit,CategoryId) VALUES (1,1,789,'Historic product','Historic plan',3,1);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO SupportTicket (ClientId,Subject,Kind,Status,CreatedAtUtc,UpdatedAtUtc,Decision,DecisionReason,Revision) VALUES ('old','Old support',0,0,'2026-01-01','2026-01-01',2,'INTERNAL OLD NOTE','old');");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO SupportMessage (SupportTicketId,AuthorId,IsAdmin,CreatedAtUtc,Text) VALUES (1,'old',0,'2026-01-01','Customer message');");
            await migrator.MigrateAsync();
            Assert.Equal(12.34m,(await db.Products.SingleAsync(x=>x.Id==1)).Price);Assert.Empty(await db.Set<ProductPrice>().ToListAsync());
            Assert.Equal("EUR",(await db.Orders.SingleAsync()).Currency);Assert.Equal(7.89m,(await db.OrderItems.SingleAsync()).PriceAtTheTime);
            var ticket=await db.Set<SupportTicket>().SingleAsync();Assert.Equal(1,ticket.CustomerActivityVersion);Assert.Null(ticket.DecisionMessage);Assert.Equal("INTERNAL OLD NOTE",ticket.DecisionReason);
            Assert.False(db.Database.HasPendingModelChanges());
        }
        finally{File.Delete(path);}
    }
    [Fact]
    public async Task Admin_seen_is_individual_versioned_and_different_from_pending_work()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();
        int id=await SupportTests.Service(db).CreateAsync("client-a",new(){Subject="Help",Text="First question"});
        var activity=new AdminActivityService(db,TimeProvider.System);
        Assert.Equal(1,(await activity.CountsAsync("client-a")).Support);Assert.Equal(1,(await activity.CountsAsync("client-b")).Support);
        long first=(await db.Set<SupportTicket>().SingleAsync()).CustomerActivityVersion;
        Assert.True(await activity.AcknowledgeAsync("client-a","Support",id,first));Assert.Equal(0,(await activity.CountsAsync("client-a")).Support);
        await SupportTests.Service(db).ReplyAsync("client-a",id,new(){Text="New information"});
        await SupportTests.Service(db).ReplyAsync("client-a",id,new(){Text="More information"});
        Assert.Equal(1,(await activity.CountsAsync("client-a")).Support);Assert.Equal(1,(await activity.CountsAsync("client-b")).Support);
        await activity.AcknowledgeAsync("client-a","Support",id,first);Assert.Equal(1,(await activity.CountsAsync("client-a")).Support);
        Assert.False(await activity.AcknowledgeAsync("client-a","Support",id,long.MaxValue));
        var purchases=new PurchaseService(db);int order=(await purchases.CreateOrderAsync("client-a",1))!.Value;await purchases.PayAsync("client-a",order);
        var reviews=new ReviewService(db,AuditTests.Audit(db),TimeProvider.System);await reviews.CreateAsync("client-a",1,new(){Rating=5,Text="Review"});
        var review=await db.Set<Review>().SingleAsync();Assert.Equal(1,(await activity.CountsAsync("client-a")).Reviews);
        await activity.AcknowledgeAsync("client-a","Reviews",review.Id,review.CustomerActivityVersion);
        Assert.Equal(0,(await activity.CountsAsync("client-a")).Reviews);Assert.Equal(ReviewStatus.Pending,review.Status);
        Assert.Equal(1,(await activity.CountsAsync("client-b")).Reviews);
        await reviews.EditAsync("client-a",review.Id,new(){Rating=4,Text="Changed review"});Assert.Equal(1,(await activity.CountsAsync("client-a")).Reviews);
        await reviews.ModerateAsync(review.Id,true,new(){Revision=review.Revision,Reason="Approved"});Assert.Equal(0,(await activity.CountsAsync("client-b")).Reviews);
    }

    [Fact]
    public async Task Admin_list_and_detail_gets_do_not_acknowledge_and_ack_requires_csrf()
    {
        await using var database=await PurchaseDatabase.CreateAsync();int id;long version;
        await using(var db=database.Open()){id=await SupportTests.Service(db).CreateAsync("client-a",new(){Subject="Unread",Text="Question"});version=(await db.Set<SupportTicket>().SingleAsync()).CustomerActivityVersion;}
        await using var factory=new PurchaseWebFactory(database);using var a=await factory.SignedIn("client-a",true);using var b=await factory.SignedIn("client-b",true);
        Assert.Contains("unread-item",await a.GetStringAsync("/admin/support"));string detail=await a.GetStringAsync($"/admin/support/{id}");
        await using(var db=database.Open())Assert.Empty(await db.Set<AdminSeenItem>().ToListAsync());
        string route=$"/admin/activity/Support/{id}/seen";
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsync(route,new FormUrlEncodedContent(new Dictionary<string,string>{{"version",version.ToString()}}))).StatusCode);
        await Post(a,route,detail,("version",version.ToString()),("AdminId","client-b"));
        await using(var db=database.Open()){Assert.Equal("client-a",(await db.Set<AdminSeenItem>().SingleAsync()).AdminId);Assert.Equal(1,(await new AdminActivityService(db,TimeProvider.System).CountsAsync("client-b")).Support);}
        Assert.DoesNotContain("unread-item",await a.GetStringAsync("/admin/support"));Assert.Contains("unread-item",await b.GetStringAsync("/admin/support"));
    }

    [Fact]
    public async Task Currency_switch_reprices_all_items_preserves_old_orders_and_rejects_missing_price_or_coupon()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();
        var purchases=new PurchaseService(db);int old=(await purchases.CreateOrderAsync("client-a",1))!.Value;
        db.AddRange(new ProductPrice{ProductId=1,Currency="USD",AmountMinor=6000},new ProductPrice{ProductId=2,Currency="USD",AmountMinor=0},new ProductPrice{ProductId=1,Currency="GBP",AmountMinor=5000});
        db.Add(new Coupon{Code="PERCENT",Kind=CouponKind.Percentage,Value=20});db.Add(new Coupon{Code="EURO",Kind=CouponKind.Fixed,Value=5});await db.SaveChangesAsync();
        var cart=new CartService(db);await cart.AddAsync("client-a",1);await cart.AddAsync("client-a",2);await cart.AddAsync("client-a",1);Assert.Equal(2,await cart.CountAsync("client-a"));
        await cart.SwitchCurrencyAsync("client-a","USD");Assert.Equal(60m,(await new PricingService(db).QuoteAsync("client-a")).Total);
        await Assert.ThrowsAsync<BusinessException>(()=>cart.CouponAsync("client-a","EURO"));await cart.CouponAsync("client-a","PERCENT");
        Assert.Equal(48m,(await new PricingService(db).QuoteAsync("client-a")).Total);
        var missing=await Assert.ThrowsAsync<BusinessException>(()=>cart.SwitchCurrencyAsync("client-a","GBP"));Assert.Contains("Viral Transitions",missing.Message);
        Assert.Equal("USD",(await cart.StateAsync("client-a")).Currency);
        int usd=(await purchases.CreateCheckoutAsync("client-a",Guid.NewGuid().ToString("N")))!.Value;
        await cart.SwitchCurrencyAsync("client-a","EUR");(await db.Products.FindAsync(1))!.Price=999m;await db.SaveChangesAsync();
        Assert.Equal(47m,(await purchases.GetOrderAsync("client-a",old))!.Total);Assert.Equal("EUR",(await purchases.GetOrderAsync("client-a",old))!.Currency);
        Assert.Equal(48m,(await purchases.GetOrderAsync("client-a",usd))!.Total);Assert.Equal("USD",(await purchases.GetOrderAsync("client-a",usd))!.Currency);
        Assert.Equal(PurchaseOutcome.Paid,await purchases.PayAsync("client-a",usd));Assert.Equal(2,await db.Licenses.CountAsync());Assert.Equal(0,await cart.CountAsync("client-a"));
        Assert.Equal(PurchaseOutcome.AlreadyPaid,await purchases.PayAsync("client-a",usd));
    }

    [Fact]
    public async Task Product_prices_have_missing_and_explicit_free_states_and_admin_does_not_copy_EUR()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();
        var admin=new ProductAdminService(db,AuditTests.Audit(db));var form=(await admin.GetFormAsync(1))!;
        form.Price=null;form.Prices=[new(){Currency="USD",Amount=0},new(){Currency="GBP",Amount=7.89m}];await admin.UpdateAsync(1,form);
        db.ChangeTracker.Clear();var p=await db.Products.Include(x=>x.CurrencyPrices).SingleAsync(x=>x.Id==1);
        Assert.False(p.HasEurPrice);Assert.Null(CurrencyCatalog.Default.Price(p,"EUR"));Assert.Equal(0m,CurrencyCatalog.Default.Price(p,"USD"));Assert.Equal(7.89m,CurrencyCatalog.Default.Price(p,"GBP"));
        Assert.Equal(47m,p.Price);Assert.DoesNotContain(p.CurrencyPrices,x=>x.Currency=="EUR");
        Assert.Null(await new PurchaseService(db).GetCheckoutAsync(1));
        int created=await admin.CreateAsync(new(){Name="Only USD",Price=null,Prices=[new(){Currency="USD",Amount=0m}]});
        db.ChangeTracker.Clear();var fresh=await db.Products.Include(x=>x.CurrencyPrices).SingleAsync(x=>x.Id==created);
        Assert.False(fresh.HasEurPrice);Assert.Null(CurrencyCatalog.Default.Price(fresh,"EUR"));Assert.Equal(0m,CurrencyCatalog.Default.Price(fresh,"USD"));
    }

    [Fact]
    public async Task Coupons_use_explicit_currency_scope_and_timezone_with_usable_named_choices()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();
        var admin=new CouponAdminService(db,AuditTests.Audit(db));
        await admin.SaveAsync(null,new(){Code="USD5",Kind=CouponKind.Fixed,Value=5,Currency="USD",Reason="Currency test",Scope="Product",ProductId=1,
            UseScheduleFields=true,StartNow=false,NoExpiry=false,ScheduleTimezone="Europe/Vilnius",StartsAtLocal=new(2030,1,1,12,0,0),EndsAtLocal=new(2030,1,2,12,0,0)});
        var coupon=await db.Set<Coupon>().SingleAsync();Assert.Equal(new DateTime(2030,1,1,10,0,0),coupon.StartsAtUtc);
        var clock=new LicenseManagementTests.FixedClock(new DateTimeOffset(2030,1,1,11,0,0,TimeSpan.Zero));var service=new CouponService(db,clock);
        Assert.Equal(5m,(await service.EvaluateAsync("client-a","USD5",[new(1,1,20m)],"USD")).Discount);
        await Assert.ThrowsAsync<BusinessException>(()=>service.EvaluateAsync("client-a","USD5",[new(1,1,20m)],"EUR"));
        await Assert.ThrowsAsync<BusinessException>(()=>admin.SaveAsync(null,new(){Code="SCOPE",Value=5,ProductId=1,Scope="All",Reason="Invalid"}));
        await Assert.ThrowsAsync<BusinessException>(()=>admin.SaveAsync(null,new(){Code="DATE",Value=5,Reason="Invalid",UseScheduleFields=true,StartNow=false,NoExpiry=false,StartsAtLocal=new(2030,1,2),EndsAtLocal=new(2030,1,1)}));
        db.Add(new Coupon{Code="MIN",Value=10,Kind=CouponKind.Percentage,MinimumTotal=10,MinimumCurrency="EUR"});await db.SaveChangesAsync();
        await Assert.ThrowsAsync<BusinessException>(()=>service.EvaluateAsync("client-a","MIN",[new(1,1,20m)],"USD"));
        await using var factory=new PurchaseWebFactory(database);using var client=await factory.SignedIn("client-b",true);
        string html=await client.GetStringAsync("/admin/coupons/create");Assert.Contains("Shake Presets",html);Assert.Contains("<select",html);Assert.DoesNotContain("Product ID",html);Assert.Contains("Time zone",html);
    }

    [Fact]
    public async Task Checkout_rejects_changed_price_until_customer_reviews_updated_total_and_keeps_replay()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var client=await factory.SignedIn("client-a");
        string first=await client.GetStringAsync("/Orders/Checkout?productId=1");
        await using(var db=database.Open()){(await db.Products.FindAsync(1))!.Price=99m;await db.SaveChangesAsync();}
        string key=Guid.NewGuid().ToString("N");var changed=await Post(client,"/Orders/Create",first,("productId","1"),("checkoutKey",key));
        Assert.Equal(HttpStatusCode.OK,changed.StatusCode);string review=await changed.Content.ReadAsStringAsync();Assert.Contains("Prices or license terms changed",review);Assert.Contains("99.00 EUR",review);
        await using(var db=database.Open())Assert.Empty(await db.Orders.ToListAsync());
        var created=await Post(client,"/Orders/Create",review,("productId","1"),("checkoutKey",key));Assert.Equal(HttpStatusCode.Redirect,created.StatusCode);
        Assert.Equal(created.Headers.Location,(await Post(client,"/Orders/Create",review,("productId","1"),("checkoutKey",key))).Headers.Location);
        await using var verify=database.Open();Assert.Single(await verify.Orders.ToListAsync());Assert.Equal(99m,(await verify.OrderItems.SingleAsync()).PriceAtTheTime);
    }

    [Fact]
    public async Task Reset_customer_sees_product_decision_and_customer_explanation_but_no_internal_reason()
    {
        await using var database=await PurchaseDatabase.CreateAsync();int ticket;
        await using(var db=database.Open()){var request=await SupportTests.Request(db);ticket=request.Ticket;await SupportTests.Service(db).ChangeAsync("client-b",ticket,"Reject",new(){Reason="INTERNAL-ONLY-NOTE",CustomerMessage="Please describe the interrupted transfer."});}
        await using var factory=new PurchaseWebFactory(database);using var client=await factory.SignedIn("client-a");string html=await client.GetStringAsync($"/support/{ticket}");
        Assert.Contains("Shake Presets",html);Assert.Contains("Declined",html);Assert.Contains("Please describe the interrupted transfer.",html);Assert.DoesNotContain("INTERNAL-ONLY-NOTE",html);
        Assert.True(html.IndexOf("Reset decision:",StringComparison.Ordinal)<html.IndexOf("aria-label=\"Conversation\"",StringComparison.Ordinal));
        await using var verify=database.Open();var notice=await verify.Notifications.SingleAsync(x=>x.EventKey==$"support-decision:{ticket}");Assert.Contains("Shake Presets",notice.Body);Assert.Contains("declined",notice.Body);
    }
}
