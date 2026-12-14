using System.Net;
using System.Text;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class ReportTests
{
    [Fact]
    public void Date_filters_reject_hidden_time_components_and_enforce_exclusive_utc_ranges()
    {
        Assert.Throws<BusinessException>(()=>UtcDateRange.Validate(new DateTime(2030,1,1,12,0,0),null));
        Assert.Throws<BusinessException>(()=>UtcDateRange.Validate(new DateTime(2030,1,2),new DateTime(2030,1,1)));
        Assert.Throws<BusinessException>(()=>UtcDateRange.Validate(new DateTime(2020,1,1),new DateTime(2030,1,1),366));
        UtcDateRange.Validate(null,null);UtcDateRange.Validate(new DateTime(2030,1,1),new DateTime(2030,1,2),366);
    }
    [Fact]
    public async Task Reports_use_integer_currency_groups_date_boundaries_and_exclude_grants_from_sales()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var db=database.Open();
        var product=await db.Products.Include(x=>x.DefaultLicensePlan).FirstAsync();
        foreach(var tuple in new[]{("EUR",1001L,100L,OrderOrigin.Purchase),("USD",1234L,34L,OrderOrigin.Purchase),("EUR",0L,0L,OrderOrigin.AdminGrant)}){
            var order=new Order("client-a",tuple.Item4){Currency=tuple.Item1,Discount=Money.Euros(tuple.Item3)};
            var item=new OrderItem(product.Id,Money.Euros(tuple.Item2));item.Snapshot(product);order.AddItem(item);order.MarkAsPaid();db.Add(order);db.Add(new License(item,DateTime.UtcNow));
        }
        await db.SaveChangesAsync();
        var ids=await db.Orders.Select(x=>x.OrderId).ToListAsync();
        await db.Database.ExecuteSqlRawAsync("UPDATE Orders SET OrderCreationDate = '2026-01-02 00:00:00'");
        db.DownloadAttempts.AddRange(new DownloadAttempt{ClientId="client-a",LicenseId=1,CreatedAtUtc=new(2026,1,2),Result=DownloadResult.TransferStarted},new DownloadAttempt{ClientId="client-a",LicenseId=1,CreatedAtUtc=new(2026,1,3),Result=DownloadResult.LimitReached});
        await db.SaveChangesAsync();
        var reports=new ReportService(db,TimeProvider.System);var query=new ReportQuery{From=new(2026,1,2),To=new(2026,1,3)};
        var data=await reports.ReadAsync(query);Assert.Equal(2,data.Orders);Assert.Equal(3,data.ActiveLicenses);Assert.Equal(1,data.TransferStarts);Assert.Equal(0,data.Rejections);
        Assert.Equal(901,data.Revenue.Single(x=>x.Currency=="EUR").TotalMinor);Assert.Equal(1200,data.Revenue.Single(x=>x.Currency=="USD").TotalMinor);
        var empty=await reports.ReadAsync(new(){From=new(2026,1,1),To=new(2026,1,2)});Assert.Empty(empty.Revenue);Assert.Equal(0,empty.Orders);
        await Assert.ThrowsAsync<BusinessException>(()=>reports.ReadAsync(new(){From=new(2020,1,1),To=new(2026,1,1)}));
        var dangerous=data with{Popular=[new(1,"=SUM(1,2)\n\"demo\"","USD",1,100)]};string csv=Encoding.UTF8.GetString(ReportService.Csv(dangerous));Assert.Contains("'=SUM(1,2)",csv);Assert.Contains("\"\"demo\"\"",csv);Assert.DoesNotContain("LicenseKey",csv);
    }
    [Fact]
    public async Task Reports_and_csv_require_admin_and_share_filters()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var customer=await factory.SignedIn("client-a");using var admin=await factory.SignedIn("client-b",true);
        foreach(var route in new[]{"/admin/dashboard","/admin/reports","/admin/reports/export"}){
            Assert.Equal(HttpStatusCode.Redirect,(await customer.GetAsync(route)).StatusCode);
            Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync(route)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.GetAsync("/admin/reports?From=2026-01-02&To=2026-01-01")).StatusCode);
    }
}
