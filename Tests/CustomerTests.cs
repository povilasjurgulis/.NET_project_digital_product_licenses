using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class CustomerTests
{
    [Fact]
    public async Task Blocking_invalidates_existing_cookie_and_blocks_service_download_and_payment()
    {
        await using var database=await PurchaseDatabase.CreateAsync(); await using var factory=new PurchaseWebFactory(database);
        using var customer=await factory.SignedIn("client-a"); using var admin=await factory.SignedIn("client-b",true);
        int license, pending; string token;
        using(var scope=factory.Services.CreateScope())
        {
            await using var db=database.Open(); var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
            (license,_) = await DownloadTests.Prepare(db,storage);
            token=(await DownloadTests.Service(db,storage).IssueAsync("client-a",license,null,null)).Token!;
            pending=(await new PurchaseService(db).CreateOrderAsync("client-a",2))!.Value;
        }
        string page=await admin.GetStringAsync("/admin/customers/client-a");
        Assert.Contains("client-a@example.test",await admin.GetStringAsync("/admin/customers?q=client-a"));
        await Post(admin,"/admin/customers/client-a/lock",page,("reason","Access review"));
        Assert.Equal(HttpStatusCode.Redirect,(await customer.GetAsync("/Licenses")).StatusCode);
        using(var scope=factory.Services.CreateScope())
        {
            await using var db=database.Open(); var downloads=DownloadTests.Service(db,scope.ServiceProvider.GetRequiredService<IFileStorage>());
            Assert.Equal(DownloadResult.AccountUnavailable,(await downloads.ConsumeAsync("client-a",token,null)).Result);
            Assert.Equal(DownloadResult.AccountUnavailable,(await downloads.IssueAsync("client-a",license,null,null)).Failure);
            Assert.Equal(PurchaseOutcome.AccountUnavailable,await new PurchaseService(db).PayAsync("client-a",pending));
            Assert.Equal(0,(await db.Licenses.SingleAsync()).DownloadCount);
        }
        await Post(admin,"/admin/customers/client-a/unlock",page,("reason","Review complete"));
        await using var verify=database.Open(); Assert.Null((await verify.Users.SingleAsync(x=>x.Id=="client-a")).LockoutEnd);
        Assert.Equal(2,await verify.AuditEntries.CountAsync(x=>x.EntityType=="Customer"));
    }
    [Fact]
    public async Task Parallel_role_changes_keep_one_active_admin_and_self_lock_is_denied()
    {
        await using var database=await PurchaseDatabase.CreateAsync(); await using var factory=new PurchaseWebFactory(database);
        using var a=await factory.SignedIn("client-a",true);using var b=await factory.SignedIn("client-b",true);
        string pageA=await a.GetStringAsync("/admin/customers/client-b");string pageB=await b.GetStringAsync("/admin/customers/client-a");
        await Post(a,"/admin/customers/client-a/lock",pageA,("reason","Self lock"));
        await using(var db=database.Open()) Assert.Null((await db.Users.SingleAsync(x=>x.Id=="client-a")).LockoutEnd);
        await Task.WhenAll(Post(a,"/admin/customers/client-b/role",pageA,("role","Client"),("reason","Role review")),
            Post(b,"/admin/customers/client-a/role",pageB,("role","Client"),("reason","Role review")));
        await using var verify=database.Open();
        var admins=await (from ur in verify.UserRoles join r in verify.Roles on ur.RoleId equals r.Id where r.Name=="Admin" select ur.UserId).ToListAsync();
        string remaining=Assert.Single(admins);
        HttpClient removed=remaining=="client-a"?b:a;
        Assert.Equal(HttpStatusCode.Redirect,(await removed.GetAsync("/admin/customers")).StatusCode);
        Assert.Single(await verify.AuditEntries.Where(x=>x.Action=="Customer.Role").ToListAsync());
    }
    [Fact]
    public async Task Customer_admin_endpoints_require_admin_and_csrf_and_do_not_show_identity_secrets()
    {
        await using var database=await PurchaseDatabase.CreateAsync(); await using var factory=new PurchaseWebFactory(database);
        using var client=await factory.SignedIn("client-a");using var admin=await factory.SignedIn("client-b",true);
        Assert.Equal(HttpStatusCode.Redirect,(await client.GetAsync("/admin/customers")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsync("/admin/customers/client-a/lock",new FormUrlEncodedContent(new Dictionary<string,string>{{"reason","Test"}}))).StatusCode);
        string page=await admin.GetStringAsync("/admin/customers/client-a");
        Assert.DoesNotContain("PasswordHash",page); Assert.DoesNotContain("SecurityStamp",page);
        Assert.Equal(HttpStatusCode.BadRequest,(await admin.GetAsync("/admin/customers?page=0")).StatusCode);
    }
}
