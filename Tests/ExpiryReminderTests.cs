using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class ExpiryReminderTests
{
    private static ExpiryReminderService Service(AppDbContext db,TimeProvider clock)=>new(db,new NotificationService(db,clock),new AccountAccess(db,clock),clock,AuditTests.Audit(db));
    [Fact]
    public async Task Controlled_time_boundaries_deduplicate_and_supersede_old_windows_and_renewed_expiry()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=new LicenseManagementTests.FixedClock(new DateTimeOffset(2030,1,1,0,0,0,TimeSpan.Zero));int offer=await RenewalTests.Seed(db,clock);
        var expiry=(await db.Licenses.SingleAsync()).ExpiresAtUtc!.Value;var service=Service(db,clock);
        clock.Now=new DateTimeOffset(expiry.AddDays(-7).AddTicks(-1),TimeSpan.Zero);Assert.Equal(0,(await service.ProcessAsync()).GeneratedCount);
        clock.Now=clock.Now.AddTicks(1);Assert.Equal(1,(await service.ProcessAsync()).GeneratedCount);Assert.Equal(0,(await service.ProcessAsync()).GeneratedCount);
        clock.Now=new DateTimeOffset(expiry.AddDays(-1),TimeSpan.Zero);Assert.Equal(1,(await service.ProcessAsync()).GeneratedCount);
        Assert.Equal(1,await db.Notifications.CountAsync(x=>x.EventKey.StartsWith("expiry:")&&x.ReadAtUtc==null));
        clock.Now=new DateTimeOffset(expiry,TimeSpan.Zero);Assert.Equal(1,(await service.ProcessAsync()).GeneratedCount);Assert.Equal(3,await db.Set<LicenseReminder>().CountAsync());
        Assert.Equal(2,await db.Notifications.CountAsync(x=>x.SupersededAtUtc!=null));
        var renew=RenewalTests.Service(db,clock);var quote=await renew.QuoteAsync("client-a",1,offer,"EUR");int order=await renew.CreateAsync("client-a",1,renew.ReviewToken("client-a",quote));await renew.PayAsync("client-a",order);
        Assert.Equal(0,await db.Notifications.CountAsync(x=>x.EventKey.StartsWith("expiry:")&&x.ReadAtUtc==null));
        var next=(await db.Licenses.AsNoTracking().SingleAsync()).ExpiresAtUtc!.Value;clock.Now=new DateTimeOffset(next.AddDays(-7),TimeSpan.Zero);Assert.Equal(1,(await service.ProcessAsync()).GeneratedCount);Assert.Equal(4,await db.Set<LicenseReminder>().CountAsync());
    }
    [Fact]
    public async Task Late_processing_never_creates_outdated_pre_expiry_notices_and_skips_unavailable_accounts()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=new LicenseManagementTests.FixedClock(new DateTimeOffset(2030,1,1,0,0,0,TimeSpan.Zero));await RenewalTests.Seed(db,clock);
        var license=await db.Licenses.SingleAsync();license.ChangeExpiry(clock.Now.UtcDateTime.AddDays(-1));await db.SaveChangesAsync();
        Assert.Equal(1,(await Service(db,clock).ProcessAsync()).GeneratedCount);Assert.Equal(ExpiryReminderKind.Expired,(await db.Set<LicenseReminder>().SingleAsync()).Kind);
        license.ChangeExpiry(null);await db.SaveChangesAsync();Assert.Equal(0,(await Service(db,clock).ProcessAsync()).GeneratedCount);
        license.ChangeExpiry(clock.Now.UtcDateTime.AddDays(6));var user=await db.Users.SingleAsync(x=>x.Id=="client-a");user.LockoutEnd=clock.Now.AddDays(1);await db.SaveChangesAsync();Assert.Equal(0,(await Service(db,clock).ProcessAsync()).GeneratedCount);
        user.LockoutEnd=null;license.Suspend();await db.SaveChangesAsync();Assert.Equal(0,(await Service(db,clock).ProcessAsync()).GeneratedCount);
    }
    [Fact]
    public async Task Independent_processors_are_atomic_and_admin_lifecycle_actions_are_protected()
    {
        await using var database=await PurchaseDatabase.CreateAsync();var clock=new LicenseManagementTests.FixedClock(new DateTimeOffset(2030,1,1,0,0,0,TimeSpan.Zero));
        await using(var db=database.Open()){await RenewalTests.Seed(db,clock);var license=await db.Licenses.SingleAsync();license.ChangeExpiry(clock.Now.UtcDateTime.AddDays(5));await db.SaveChangesAsync();}
        await using(var a=database.Open())await using(var b=database.Open()){
            var runs=await Task.WhenAll(Task.Run(()=>Service(a,clock).ProcessAsync()),Task.Run(()=>Service(b,clock).ProcessAsync()));Assert.Equal(1,runs.Sum(x=>x.GeneratedCount));
        }
        await using(var db=database.Open()){Assert.Single(await db.Set<LicenseReminder>().ToListAsync());var lifecycle=new LicenseLifecycleService(db,clock,Service(db,clock));Assert.Single((await lifecycle.ListAsync(new(){Status="expiring7"})).Items);Assert.Empty((await lifecycle.ListAsync(new(){Status="expired"})).Items);}
        await using var factory=new PurchaseWebFactory(database);using var owner=await factory.SignedIn("client-a");using var admin=await factory.SignedIn("client-b",true);
        Assert.Equal(System.Net.HttpStatusCode.Redirect,(await owner.GetAsync("/admin/license-lifecycle")).StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest,(await admin.PostAsync("/admin/license-lifecycle/run-reminders",new FormUrlEncodedContent([]))).StatusCode);
        string page=await admin.GetStringAsync("/admin/license-lifecycle?Status=all");Assert.Contains("Run reminder check",page);await Post(admin,"/admin/license-lifecycle/run-reminders",page);
    }
}
