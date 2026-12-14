using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using static LicenseManager.Tests.PurchaseWebTests;
namespace LicenseManager.Tests;
public class UxRegressionTests
{
    [Fact]
    public async Task Individual_limit_changes_do_not_modify_the_plan_or_another_customers_license()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var purchases=new PurchaseService(db);
        foreach(string client in new[]{"client-a","client-b"}){int order=(await purchases.CreateOrderAsync(client,1))!.Value;await purchases.PayAsync(client,order);}
        var all=await db.Licenses.OrderBy(x=>x.LicenseId).ToListAsync();int otherLimit=all[1].DownloadLimit,planLimit=(await db.LicensePlans.SingleAsync()).DownloadLimit;
        await LicenseManagementTests.Admin(db).ChangeAsync(all[0].LicenseId,"Limit",new(){DownloadLimit=42,Reason="Individual allowance"});
        await using var verify=database.Open();Assert.Equal(42,(await verify.Licenses.SingleAsync(x=>x.LicenseId==all[0].LicenseId)).DownloadLimit);Assert.Equal(otherLimit,(await verify.Licenses.SingleAsync(x=>x.LicenseId==all[1].LicenseId)).DownloadLimit);Assert.Equal(planLimit,(await verify.LicensePlans.SingleAsync()).DownloadLimit);
    }
    [Fact]
    public async Task Optional_generic_compatibility_and_selected_products_beyond_initial_choices_survive_forms()
    {
        await using var database=await PurchaseDatabase.CreateAsync();int selected;
        await using(var db=database.Open()){
            for(int i=0;i<110;i++)db.Add(new Product($"A product {i:000}",1m));await db.SaveChangesAsync();var service=new ProductAdminService(db,AuditTests.Audit(db));selected=await service.CreateAsync(new(){Name="ZZZ E-book",Price=5m,Kind="E-books",Compatibility=null});
            var product=await new CatalogService(db).GetAsync(selected);Assert.Equal("",product!.Compatibility);Assert.Equal("E-books",product.Kind);
            var choices=await new NamedChoicesService(db).ProductsAsync(selected);Assert.Equal(100,choices.Count);Assert.Contains(choices,x=>x.Value==selected.ToString());
            var form=new LicenseManager.Web.ViewModels.GrantLicenseForm{ProductId=selected};await LicenseManagementTests.Admin(db).FillGrantAsync(form);Assert.Contains(form.Products,x=>x.Id==selected);
        }
        await using var factory=new PurchaseWebFactory(database);using var customer=await factory.SignedIn("client-a");using var admin=await factory.SignedIn("client-b",true);using var anonymous=factory.Anonymous();
        foreach(var client in new[]{anonymous,customer})Assert.Equal(HttpStatusCode.Redirect,(await client.GetAsync("/admin/options/products?q=E-book")).StatusCode);
        string options=await admin.GetStringAsync("/admin/options/products?q=E-book");Assert.Contains("ZZZ E-book",options);Assert.DoesNotContain("@example.test",options);
        string report=await admin.GetStringAsync($"/admin/reports?ProductId={selected}");Assert.Contains("data-product-selector",report);Assert.Contains($"value=\"{selected}\" selected=\"selected\"",report);Assert.DoesNotContain("Find product",report);
        string page=await customer.GetStringAsync($"/products/{selected}");Assert.DoesNotContain("Software compatibility:",page);Assert.DoesNotContain("Additional requirements:",page);
    }
    [Fact]
    public async Task Additive_migration_keeps_manual_free_missing_prices_and_historical_snapshots()
    {
        string path=Path.Combine(Path.GetTempPath(),$"media-fx-migration-{Guid.NewGuid():N}.db");
        try{
            await using var db=new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options);var migration=db.GetService<IMigrator>();await migration.MigrateAsync("20261214003451_AddApiKeyRotation");
            await db.Database.ExecuteSqlRawAsync("UPDATE Products SET Price=1234, Compatibility='Windows 11',CoverPath='/images/transitions.svg' WHERE Id=1;");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO ProductPrice(ProductId,Currency,AmountMinor) VALUES(1,'USD',0);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO AspNetUsers(Id,EmailConfirmed,PhoneNumberConfirmed,TwoFactorEnabled,LockoutEnabled,AccessFailedCount) VALUES('historic',0,0,0,0,0);");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO Orders(ClientId,OrderCreationDate,PaymentStatus,Origin,Discount,Currency) VALUES('historic','2026-01-01',1,0,0,'GBP');");
            await db.Database.ExecuteSqlRawAsync("INSERT INTO OrderItems(OrderId,ProductId,PriceAtTheTime,ProductName,PlanName,DownloadLimit,CategoryId) VALUES(1,1,789,'Historic product','Historic plan',3,1);");
            await db.Database.MigrateAsync();var product=await db.Products.Include(x=>x.CurrencyPrices).SingleAsync(x=>x.Id==1);Assert.Equal(12.34m,product.Price);Assert.Equal("Windows 11",product.Compatibility);Assert.Equal("/images/transitions.svg",product.CoverPath);Assert.Equal(PriceMode.Manual,product.CurrencyPrices.Single().Mode);Assert.Equal(0,product.CurrencyPrices.Single().AmountMinor);
            Assert.Equal(0m,CurrencyCatalog.Default.Price(product,"USD"));Assert.Null(CurrencyCatalog.Default.Price(product,"GBP"));Assert.Equal("GBP",(await db.Orders.SingleAsync()).Currency);Assert.Equal(7.89m,(await db.OrderItems.SingleAsync()).PriceAtTheTime);Assert.False(db.Database.HasPendingModelChanges());
        }finally{File.Delete(path);}
    }
    [Fact]
    public async Task Rendered_pages_use_neutral_actions_and_accessible_download_information()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using(var db=database.Open()){var p=new PurchaseService(db);int order=(await p.CreateOrderAsync("client-a",1))!.Value;await p.PayAsync("client-a",order);}
        await using var factory=new PurchaseWebFactory(database);using var customer=await factory.SignedIn("client-a");using var admin=await factory.SignedIn("client-b",true);
        foreach(var url in new[]{"/Home/Privacy","/Licenses","/Licenses/Details/1","/Downloads/History","/Orders/Checkout?productId=1","/Orders/Details/1"}){
            string html=await customer.GetStringAsync(url);Assert.DoesNotContain("academic demo",html,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("simulated payment",html,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("transfer starts",html,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("Trasnfer",html);
        }
        string library=await customer.GetStringAsync("/Licenses");Assert.Contains("Each started download uses one attempt, even if you cancel it before it finishes.",library);Assert.Contains("<summary aria-label=\"How download attempts are counted\">",library);
        Assert.Contains("Place order",await customer.GetStringAsync("/Orders/Checkout?productId=1"));string details=await admin.GetStringAsync("/admin/licenses/1");Assert.Contains("only to this license",details);
    }
}
