using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class DownloadTests
{
    internal static DownloadService Service(AppDbContext db,IFileStorage storage,TimeProvider? clock=null)=>new(db,storage,clock??TimeProvider.System,NullLogger<DownloadService>.Instance);
    internal static async Task<(int License,int Release)> Prepare(AppDbContext db,IFileStorage storage,int limit=1)
    {
        var plan=await db.LicensePlans.SingleAsync();plan.DownloadLimit=limit;await db.SaveChangesAsync();
        var purchase=new PurchaseService(db);int order=(await purchase.CreateOrderAsync("client-a",1))!.Value;await purchase.PayAsync("client-a",order);
        int license=(await db.Licenses.SingleAsync()).LicenseId;
        var releases=ReleaseTests.Service(db,storage);int release=await releases.UploadAsync(1,ReleaseTests.Form());await releases.ChangeAsync(release,"Publish");
        return(license,release);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Independent_contexts_allow_only_one_last_quota_or_one_ticket_use(bool sameTicket)
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        int license,release;string first,second;
        await using(var seed=database.Open())
        {
            (license,release)=await Prepare(seed,storage);
            var service=Service(seed,storage);
            first=(await service.IssueAsync("client-a",license,release,"127.0.0.1")).Token!;
            second=sameTicket?first:(await service.IssueAsync("client-a",license,release,"127.0.0.1")).Token!;
            Assert.Equal(0,(await seed.Licenses.AsNoTracking().SingleAsync()).DownloadCount);
            Assert.DoesNotContain(await seed.DownloadTickets.ToListAsync(),t=>t.TokenHash==first);
        }
        await using var one=database.Open();await using var two=database.Open();
        var ready=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<DownloadTransfer> Go(AppDbContext context,string token){await ready.Task;return await Service(context,storage).ConsumeAsync("client-a",token,"127.0.0.1");}
        var a=Task.Run(()=>Go(one,first));var b=Task.Run(()=>Go(two,second));ready.SetResult();
        var results=await Task.WhenAll(a,b);
        Assert.Single(results,x=>x.Result==DownloadResult.TransferStarted);
        Assert.Contains(results,x=>x.Result==(sameTicket?DownloadResult.InvalidTicket:DownloadResult.LimitReached));
        foreach(var result in results) if(result.Stream is not null) await result.Stream.DisposeAsync();
        await using var verify=database.Open();
        Assert.Equal(1,(await verify.Licenses.SingleAsync()).DownloadCount);
        Assert.Equal(1,await verify.DownloadTickets.CountAsync(x=>x.ConsumedAtUtc!=null));
        Assert.Equal(2,await verify.DownloadAttempts.CountAsync());
    }

    [Theory]
    [InlineData("missing",DownloadResult.MissingFile)]
    [InlineData("expired",DownloadResult.Expired)]
    [InlineData("suspended",DownloadResult.Suspended)]
    [InlineData("ticket-expired",DownloadResult.InvalidTicket)]
    [InlineData("archived",DownloadResult.ReleaseUnavailable)]
    public async Task Revalidation_rejects_changed_permissions_and_missing_files_without_quota(string change,DownloadResult expected)
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var db=database.Open();var(license,release)=await Prepare(db,storage);
        var clock=new LicenseManagementTests.FixedClock(DateTimeOffset.UtcNow);var service=Service(db,storage,clock);
        string token=(await service.IssueAsync("client-a",license,release,null)).Token!;
        if(change=="missing") storage.Delete((await db.ProductReleases.SingleAsync()).StorageKey);
        if(change=="expired") { (await db.Licenses.SingleAsync()).ChangeExpiry(clock.Now.UtcDateTime.AddSeconds(-1));await db.SaveChangesAsync(); }
        if(change=="suspended") { (await db.Licenses.SingleAsync()).Suspend();await db.SaveChangesAsync(); }
        if(change=="ticket-expired") clock.Now=clock.Now.AddSeconds(60);
        if(change=="archived") await ReleaseTests.Service(db,storage).ChangeAsync(release,"Archive");
        Assert.Equal(expected,(await service.ConsumeAsync("client-a",token,null)).Result);
        await using var verify=database.Open();
        Assert.Equal(0,(await verify.Licenses.SingleAsync()).DownloadCount);
        Assert.Null((await verify.DownloadTickets.SingleAsync()).ConsumedAtUtc);
        Assert.Equal(expected,(await verify.DownloadAttempts.SingleAsync()).Result);
    }

    [Fact]
    public async Task Wrong_owner_unknown_ticket_and_wrong_product_never_expose_or_consume_owner_data()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var db=database.Open();var(license,release)=await Prepare(db,storage,2);var service=Service(db,storage);
        Assert.Equal(DownloadResult.InvalidLicense,(await service.IssueAsync("client-b",license,release,null)).Failure);
        string token=(await service.IssueAsync("client-a",license,release,null)).Token!;
        Assert.Equal(DownloadResult.InvalidTicket,(await service.ConsumeAsync("client-b",token,null)).Result);
        Assert.Equal(DownloadResult.InvalidTicket,(await service.ConsumeAsync("client-b","unknown",null)).Result);
        var history=await service.HistoryAsync("client-b",new());
        Assert.All(history.Items,x=>{Assert.Null(x.LicenseId);Assert.Null(x.ProductReleaseId);});
        var success=await service.ConsumeAsync("client-a",token,null);Assert.Equal(DownloadResult.TransferStarted,success.Result);await success.Stream!.DisposeAsync();
        Assert.Equal(DownloadResult.InvalidTicket,(await service.ConsumeAsync("client-a",token,null)).Result);
        await using var verify=database.Open();Assert.Equal(1,(await verify.Licenses.SingleAsync()).DownloadCount);
    }

    [Fact]
    public async Task Zero_limit_and_foreign_product_release_are_rejected_and_recorded()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var db=database.Open();var(license,release)=await Prepare(db,storage,0);var service=Service(db,storage);
        Assert.Equal(DownloadResult.LimitReached,(await service.IssueAsync("client-a",license,release,null)).Failure);
        await LicenseManagementTests.Admin(db).ChangeAsync(license,"Limit",new(){Reason="Enable",DownloadLimit=1});
        var releases=ReleaseTests.Service(db,storage);int other=await releases.UploadAsync(2,ReleaseTests.Form());await releases.ChangeAsync(other,"Publish");
        Assert.Equal(DownloadResult.ReleaseUnavailable,(await service.IssueAsync("client-a",license,other,null)).Failure);
        Assert.Empty(await db.DownloadTickets.ToListAsync());
        Assert.Equal(0,(await db.Licenses.AsNoTracking().SingleAsync()).DownloadCount);
        Assert.All(await db.DownloadAttempts.ToListAsync(),x=>Assert.Null(x.ProductReleaseId));
    }

    [Fact]
    public async Task Failed_attempt_insert_rolls_back_both_ticket_and_quota()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var db=database.Open();var(license,release)=await Prepare(db,storage);var service=Service(db,storage);
        string token=(await service.IssueAsync("client-a",license,release,null)).Token!;
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailAttempt BEFORE INSERT ON DownloadAttempts BEGIN SELECT RAISE(ABORT,'test'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(()=>service.ConsumeAsync("client-a",token,null));
        await using var verify=database.Open();Assert.Equal(0,(await verify.Licenses.SingleAsync()).DownloadCount);Assert.Null((await verify.DownloadTickets.SingleAsync()).ConsumedAtUtc);
    }

    [Fact]
    public async Task Http_purchase_to_real_zip_head_range_replay_limit_and_admin_reset_work()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using(var scope=factory.Services.CreateScope())
        {
            var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();await using var db=database.Open();
            var plan=await db.LicensePlans.SingleAsync();plan.DownloadLimit=1;await db.SaveChangesAsync();
            var releases=ReleaseTests.Service(db,storage);int release=await releases.UploadAsync(1,ReleaseTests.Form());await releases.ChangeAsync(release,"Publish");
        }
        using var client=await factory.SignedIn("client-a");
        string checkout=await client.GetStringAsync("/Orders/Checkout?productId=1");
        var created=await Post(client,"/Orders/Create",checkout,("productId","1"));string orderPage=await client.GetStringAsync(created.Headers.Location!);
        int order,license,releaseId;await using(var db=database.Open()){order=(await db.Orders.SingleAsync()).OrderId;releaseId=(await db.ProductReleases.SingleAsync()).Id;}
        await Post(client,$"/Orders/Pay/{order}",orderPage);
        await using(var db=database.Open()) license=(await db.Licenses.SingleAsync()).LicenseId;
        string details=await client.GetStringAsync($"/Licenses/Details/{license}");
        Assert.Contains("Download ZIP",WebUtility.HtmlDecode(details));
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsync($"/licenses/{license}/download-tickets",new FormUrlEncodedContent(new[]{KeyValuePair.Create("releaseId",releaseId.ToString())}))).StatusCode);
        var issued=await Post(client,$"/licenses/{license}/download-tickets",details,("releaseId",releaseId.ToString()));string url=issued.Headers.Location!.OriginalString;
        Assert.Equal(HttpStatusCode.MethodNotAllowed,(await client.SendAsync(new HttpRequestMessage(HttpMethod.Head,url))).StatusCode);
        var request=new HttpRequestMessage(HttpMethod.Get,url);request.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(0,3);
        var response=await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK,response.StatusCode);Assert.Equal("application/zip",response.Content.Headers.ContentType!.MediaType);
        Assert.Equal(ReleaseTests.Zip(),await response.Content.ReadAsByteArrayAsync());Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Null(response.Headers.ETag);Assert.False(response.Headers.Contains("Accept-Ranges"));
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync(url)).StatusCode);
        var denied=await Post(client,$"/licenses/{license}/download-tickets",details,("releaseId",releaseId.ToString()));
        Assert.Contains("/Licenses/Details/",denied.Headers.Location!.OriginalString);
        Assert.Contains("limit",WebUtility.HtmlDecode(await client.GetStringAsync("/downloads/history")),StringComparison.OrdinalIgnoreCase);
        using var admin=await factory.SignedIn("client-b",true);string adminPage=await admin.GetStringAsync($"/admin/licenses/{license}");
        await Post(admin,$"/admin/licenses/{license}/reset-downloads",adminPage,("Reason","Demo reset"));
        var after=await Post(client,$"/licenses/{license}/download-tickets",details,("releaseId",releaseId.ToString()));
        Assert.Equal(HttpStatusCode.OK,(await client.GetAsync(after.Headers.Location!)).StatusCode);
        await using(var db=database.Open()) {Assert.Equal(1,(await db.Licenses.SingleAsync()).DownloadCount);Assert.Equal(2,await db.DownloadAttempts.CountAsync(x=>x.Result==DownloadResult.TransferStarted));Assert.True(await db.AuditEntries.AnyAsync(x=>x.Action=="License.Reset"));}
    }
}
