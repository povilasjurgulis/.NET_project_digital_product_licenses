using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class NotificationTests
{
    [Fact]
    public async Task Support_and_license_events_notify_owner_without_notifying_customer_own_reply()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var request=await SupportTests.Request(db);
        var service=SupportTests.Service(db);
        int before=await db.Notifications.CountAsync();await service.ReplyAsync("client-a",request.Ticket,new(){Text="More detail"});
        Assert.Equal(before,await db.Notifications.CountAsync());
        await service.ReplyAsync("client-b",request.Ticket,new(){Text="Reviewed"},true);
        await service.ChangeAsync("client-b",request.Ticket,"Approve",new(){Reason="Approved"});
        Assert.Equal(1,await db.Notifications.CountAsync(x=>x.EventKey.StartsWith("support-reply:")));
        Assert.Equal(1,await db.Notifications.CountAsync(x=>x.EventKey.StartsWith("support-decision:")));
        Assert.Equal(0,await db.Notifications.CountAsync(x=>x.Title=="Download counter reset")); // One decision notification, no duplicate generic reset.
        Assert.All(await db.Notifications.ToListAsync(),x=>Assert.Equal("client-a",x.ClientId));
    }
    [Fact]
    public async Task Queue_does_not_save_early_deduplicates_and_failure_rolls_back_payment()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();
        var notifications=new NotificationService(db,TimeProvider.System);
        await notifications.QueueAsync("client-a","event","Title","Body","/Licenses");
        await notifications.QueueAsync("client-a","event","Title","Body","/Licenses");
        await using(var verify=database.Open())Assert.Empty(await verify.Set<Notification>().ToListAsync());
        await db.SaveChangesAsync();Assert.Single(await db.Set<Notification>().ToListAsync());
        int id=(await new PurchaseService(db).CreateOrderAsync("client-a",1))!.Value;
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailNotification BEFORE INSERT ON Notifications BEGIN SELECT RAISE(ABORT, 'test'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(()=>new PurchaseService(db).PayAsync("client-a",id));
        await using var check=database.Open();Assert.Empty(await check.Licenses.ToListAsync());
        Assert.Equal(OrderPaymentStatus.Pending,(await check.Orders.SingleAsync()).PaymentStatus);
    }
    [Fact]
    public async Task Publication_notifies_each_owner_once_even_with_multiple_licenses_and_audit_rollback_keeps_notifications_atomic()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var db=database.Open();var purchases=new PurchaseService(db);
        foreach(int product in new[]{1,1}) { int order=(await purchases.CreateOrderAsync("client-a",product))!.Value;await purchases.PayAsync("client-a",order); }
        var releases=ReleaseTests.Service(db,storage);int release=await releases.UploadAsync(1,ReleaseTests.Form("notification-test"));
        await releases.ChangeAsync(release,"Publish");
        Assert.Single(await db.Set<Notification>().Where(x=>x.EventKey==$"release:{release}").ToListAsync());
        Assert.Equal(2,await db.Set<Notification>().CountAsync(x=>x.EventKey.StartsWith("payment:")));
        await Assert.ThrowsAsync<BusinessException>(()=>releases.ChangeAsync(release,"Publish"));
        int draft=await releases.UploadAsync(1,ReleaseTests.Form("rollback-notice"));
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailAudit BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'test'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(()=>releases.ChangeAsync(draft,"Publish"));
        await using var verify=database.Open();Assert.False(await verify.Set<Notification>().AnyAsync(x=>x.EventKey==$"release:{draft}"));
        Assert.Equal(ReleaseStatus.Draft,(await verify.ProductReleases.SingleAsync(x=>x.Id==draft)).Status);
    }
    [Fact]
    public async Task Notifications_are_owned_and_read_actions_need_csrf()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        long id;
        await using(var db=database.Open()) {var service=new NotificationService(db,TimeProvider.System);await service.QueueAsync("client-a","test","Private notice","Only owner","/Licenses");await db.SaveChangesAsync();id=(await db.Set<Notification>().SingleAsync()).Id;}
        using var a=await factory.SignedIn("client-a");using var b=await factory.SignedIn("client-b",true);
        string page=await a.GetStringAsync("/notifications");Assert.Contains("Private notice",page);Assert.Contains("1 unread",page);
        string other=await b.GetStringAsync("/notifications");Assert.DoesNotContain("Private notice",other);
        Assert.Equal(HttpStatusCode.NotFound,(await Post(b,$"/notifications/{id}/read",other)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsync($"/notifications/{id}/read",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode);
        await Post(a,$"/notifications/{id}/read",page);await Post(a,"/notifications/read-all",page);
        await using var verify=database.Open();Assert.NotNull((await verify.Set<Notification>().SingleAsync()).ReadAtUtc);
    }
}
