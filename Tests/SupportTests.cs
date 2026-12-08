using System.Net;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class SupportTests
{
    [Fact]
    public async Task Rejection_and_close_never_reset_and_new_request_requires_reaching_limit()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var request=await Request(db);
        await Service(db).ChangeAsync("client-b",request.Ticket,"Reject",new(){Reason="Insufficient reason",CustomerMessage="Please contact us with more detail."});
        await Service(db).ChangeAsync("client-b",request.Ticket,"Approve",new(){Reason="Replay after rejection"});
        Assert.Equal(3,(await db.Licenses.SingleAsync()).DownloadCount);
        int next=await Service(db).CreateAsync("client-a",new(){Subject="Another request",Kind=SupportKind.DownloadReset,LicenseId=request.License,Text="More information"});
        await Service(db).CloseAsync("client-a",next);
        Assert.Equal(ResetDecision.Rejected,(await db.Set<SupportTicket>().SingleAsync(x=>x.Id==next)).Decision);
        await Assert.ThrowsAsync<BusinessException>(()=>Service(db).CreateAsync("client-b",new(){Subject="Foreign",Kind=SupportKind.DownloadReset,LicenseId=request.License,Text="No"}));
        await LicenseManagementTests.Admin(db).ChangeAsync(request.License,"Reset",new(){Reason="Counter reset"});
        await Assert.ThrowsAsync<BusinessException>(()=>Service(db).CreateAsync("client-a",new(){Subject="Not exhausted",Kind=SupportKind.DownloadReset,LicenseId=request.License,Text="No"}));
    }
    internal static SupportService Service(AppDbContext db)=>new(db,LicenseManagementTests.Admin(db),AuditTests.Audit(db),TimeProvider.System);
    internal static async Task<(int Ticket,int License,string Key)> Request(AppDbContext db)
    {
        var purchases=new PurchaseService(db); int order=(await purchases.CreateOrderAsync("client-a",1))!.Value;await purchases.PayAsync("client-a",order);
        var license=await db.Licenses.SingleAsync(); while(license.TryUseDownload()) { } await db.SaveChangesAsync();
        int ticket=await Service(db).CreateAsync("client-a",new(){Subject="Reset please",Kind=SupportKind.DownloadReset,LicenseId=license.LicenseId,Text="Interrupted transfers"});
        return(ticket,license.LicenseId,license.LicenseKey);
    }
    [Fact]
    public async Task Parallel_approval_resets_once_and_replay_preserves_later_downloads()
    {
        await using var database=await PurchaseDatabase.CreateAsync(); int ticket,license;string key;
        await using(var db=database.Open()) { (ticket,license,key)=await Request(db);
            await Assert.ThrowsAsync<BusinessException>(()=>Service(db).CreateAsync("client-a",new(){Subject="Duplicate",Kind=SupportKind.DownloadReset,LicenseId=license,Text="Again"})); }
        using var barrier=new Barrier(2);
        async Task Approve() { await using var db=database.Open();barrier.SignalAndWait();await Service(db).ChangeAsync("client-b",ticket,"Approve",new(){Reason="Approved after review"}); }
        await Task.WhenAll(Task.Run(Approve),Task.Run(Approve));
        await using(var db=database.Open())
        {
            var l=await db.Licenses.SingleAsync();Assert.Equal(0,l.DownloadCount);Assert.Equal(key,l.LicenseKey);
            Assert.True(l.TryUseDownload());await db.SaveChangesAsync();
        }
        await using(var db=database.Open()) await Service(db).ChangeAsync("client-b",ticket,"Approve",new(){Reason="Replay"});
        await using var verify=database.Open();
        Assert.Equal(1,(await verify.Licenses.SingleAsync()).DownloadCount);
        Assert.Equal(ResetDecision.Approved,(await verify.Set<SupportTicket>().SingleAsync()).Decision);
        Assert.Single(await verify.AuditEntries.Where(x=>x.Action=="License.Reset").ToListAsync());
        Assert.Single(await verify.AuditEntries.Where(x=>x.Action=="Support.Approve").ToListAsync());
    }
    [Fact]
    public async Task Audit_failure_rolls_back_both_request_decision_and_counter_reset()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var request=await Request(db);
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailAudit BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'test'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(()=>Service(db).ChangeAsync("client-b",request.Ticket,"Approve",new(){Reason="Review"}));
        await using var verify=database.Open();Assert.Equal(3,(await verify.Licenses.SingleAsync()).DownloadCount);
        Assert.Equal(ResetDecision.Pending,(await verify.Set<SupportTicket>().SingleAsync()).Decision);
    }
    [Fact]
    public async Task Support_http_encodes_messages_checks_owner_and_allows_admin_reply_and_customer_close()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var a=await factory.SignedIn("client-a");using var b=await factory.SignedIn("client-b",true);
        string form=await a.GetStringAsync("/support/create");
        Assert.Contains("action=\"/support\"",form);
        var created=await Post(a,"/support",form,("Subject","Help"),("Text","<script>test</script>"),("Kind","General"),("ClientId","client-b"));
        string location=created.Headers.Location!.OriginalString; string page=await a.GetStringAsync(location);
        Assert.Contains("&lt;script&gt;test&lt;/script&gt;",page);Assert.DoesNotContain("<script>test",page);
        Assert.Equal(HttpStatusCode.NotFound,(await b.GetAsync(location)).StatusCode); // Admin does not bypass customer ownership.
        string otherForm=await b.GetStringAsync("/support");
        Assert.Equal(HttpStatusCode.NotFound,(await Post(b,location+"/messages",otherForm,("Text","Foreign"))).StatusCode);
        string adminPage=await b.GetStringAsync("/admin"+location);
        await Post(b,"/admin"+location+"/messages",adminPage,("Text","We can help."));
        Assert.Contains("Waiting for customer",await a.GetStringAsync(location));
        await Post(a,location+"/messages",page,("Text","Thanks"));
        await Post(a,location+"/close",page);
        await Post(a,location+"/messages",page,("Text","Cannot post after close"));
        await using var db=database.Open();Assert.Equal("client-a",(await db.Set<SupportTicket>().SingleAsync()).ClientId);
        Assert.Equal(3,await db.Set<SupportMessage>().CountAsync());
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsync(location+"/close",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.GetAsync("/support?page=0")).StatusCode);
    }
}
