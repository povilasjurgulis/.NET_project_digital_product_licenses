using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class LicenseManagementTests
{
    internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; }=now;
        public override DateTimeOffset GetUtcNow()=>Now;
    }
    internal static LicenseAdminService Admin(AppDbContext db,TimeProvider? clock=null)=>new(db,AuditTests.Audit(db),clock??TimeProvider.System,new AuditReader(db));

    [Fact]
    public async Task Purchase_copies_plan_and_expiry_and_plan_edits_do_not_change_existing_license()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var db=database.Open();
        var clock=new FixedClock(new DateTimeOffset(2026,1,1,0,0,0,TimeSpan.Zero));
        var plan=await db.LicensePlans.SingleAsync();plan.DownloadLimit=2;plan.ValidityDays=10;
        await db.SaveChangesAsync();
        var service=new PurchaseService(db,clock);
        int id=(await service.CreateOrderAsync("client-a",1))!.Value;await service.PayAsync("client-a",id);
        var license=await db.Licenses.SingleAsync();
        Assert.Equal(2,license.DownloadLimit);Assert.Equal(clock.Now.UtcDateTime.AddDays(10),license.ExpiresAtUtc);
        plan.DownloadLimit=99;plan.ValidityDays=100;await db.SaveChangesAsync();
        Assert.Equal(2,license.DownloadLimit);Assert.True(license.CanDownload(clock.Now.UtcDateTime));
        clock.Now=clock.Now.AddDays(10);Assert.False(license.CanDownload(clock.Now.UtcDateTime));
        Assert.Equal(PurchaseOutcome.AlreadyPaid,await service.PayAsync("client-a",id));
    }

    [Fact]
    public async Task Admin_changes_reset_bulk_and_grant_preserve_keys_counters_and_audit()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var db=database.Open();
        var service=new PurchaseService(db);
        int order=(await service.CreateOrderAsync("client-a",1))!.Value;await service.PayAsync("client-a",order);
        var license=await db.Licenses.SingleAsync();string key=license.LicenseKey;int id=license.LicenseId;
        Assert.True(license.TryUseDownload());Assert.True(license.TryUseDownload());await db.SaveChangesAsync();
        var admin=Admin(db);
        await admin.ChangeAsync(id,"Limit",new(){Reason="Lower",DownloadLimit=1});
        Assert.Equal(2,license.DownloadCount);Assert.False(license.CanDownload());
        await admin.ChangeAsync(id,"Suspend",new(){Reason="Suspend"});
        await admin.ChangeAsync(id,"Reset",new(){Reason="Reset"});
        Assert.Equal(0,license.DownloadCount);Assert.False(license.IsActive);Assert.Equal(key,license.LicenseKey);
        await admin.BulkAsync(new(){Ids=new[]{id},Action="Activate",Reason="Bulk"});
        Assert.True(license.IsActive);
        await admin.ChangeAsync(id,"Expiry",new(){Reason="Expired",ExpiresAtUtc=DateTime.UtcNow.AddMinutes(-1)});
        Assert.False(license.CanDownload());
        await Assert.ThrowsAsync<BusinessException>(()=>admin.BulkAsync(new(){Ids=new[]{id,id},Action="Suspend",Reason="Invalid"}));
        int grant=await admin.GrantAsync(new(){ClientEmail="client-b@example.test",ProductId=1,Reason="Compensation"});
        var granted=await db.Licenses.Include(x=>x.OrderItem.Order).SingleAsync(x=>x.LicenseId==grant);
        Assert.Equal(OrderOrigin.AdminGrant,granted.OrderItem.Order.Origin);Assert.Equal(0m,granted.OrderItem.PriceAtTheTime);
        Assert.Equal("client-b",granted.OrderItem.Order.ClientId);
        Assert.DoesNotContain(await db.AuditEntries.ToListAsync(), x=>x.Before.Contains(key) || x.After.Contains(key));
        Assert.True(await db.AuditEntries.AnyAsync(x=>x.Action=="License.Reset"));
    }

    [Fact]
    public async Task Admin_grant_and_actions_work_with_csrf_and_client_has_only_own_grant()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var factory=new PurchaseWebFactory(database);
        using var client=await factory.SignedIn("client-a");
        Assert.Equal(HttpStatusCode.Redirect,(await client.GetAsync("/admin/licenses")).StatusCode);
        using var admin=await factory.SignedIn("client-b",true);
        string form=await admin.GetStringAsync("/admin/licenses/grant");
        var response=await Post(admin,"/admin/licenses/grant",form,("ClientEmail","client-a@example.test"),("ProductId","1"),("Reason","Test grant"));
        Assert.Equal(HttpStatusCode.Redirect,response.StatusCode);
        string page=await admin.GetStringAsync(response.Headers.Location!);
        int id;await using(var db=database.Open()) id=(await db.Licenses.SingleAsync()).LicenseId;
        Assert.Contains($"/admin/licenses/{id}/reset-downloads",page);
        Assert.Equal(HttpStatusCode.Redirect,(await Post(admin,$"/admin/licenses/{id}/suspend",page,("Reason","Test"))).StatusCode);
        string details=await client.GetStringAsync($"/Licenses/Details/{id}");
        Assert.Contains("Suspended",details);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsync($"/admin/licenses/{id}/activate",new FormUrlEncodedContent(new[]{KeyValuePair.Create("Reason","x")}))).StatusCode);
        Assert.Contains("Standartinis",await admin.GetStringAsync("/admin/license-plans"));
    }
}
