using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class IntegrationApiTests
{
    private static async Task<ApiKeyCreated> Key(PurchaseWebFactory factory,string owner,params string[] scopes)
    {
        using var scope=factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApiKeyService>().CreateAsync(owner,new(){Name="Test integration",Scopes=scopes});
    }
    [Fact]
    public async Task Key_is_shown_once_hashed_scoped_owned_revocable_and_cookie_is_insufficient()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var factory=new PurchaseWebFactory(database);
        using var owner=await factory.SignedIn("client-a");
        string page=await owner.GetStringAsync("/settings/api-keys");
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsync("/settings/api-keys",new FormUrlEncodedContent([]))).StatusCode);
        var created=await Post(owner,"/settings/api-keys",page,("Name","Automation"),("ValidDays","30"),("Scopes","orders:read"));
        string once=await created.Content.ReadAsStringAsync();
        var secret=System.Text.RegularExpressions.Regex.Match(once,"value=\"(cvk_[a-f0-9]{64})\"").Groups[1].Value;
        Assert.NotEmpty(secret);
        Assert.DoesNotContain(secret,await owner.GetStringAsync("/settings/api-keys"));
        Assert.DoesNotContain("Automation",await owner.GetStringAsync("/settings/api-keys?q=Other"));
        Assert.Contains("Automation",await owner.GetStringAsync("/settings/api-keys?status=active"));
        Assert.DoesNotContain("Automation",await owner.GetStringAsync("/settings/api-keys?status=revoked"));
        await using(var db=database.Open()) {var saved=await db.Set<ApiKey>().SingleAsync();Assert.Equal(ApiKeyService.Hash(secret),saved.SecretHash);Assert.NotEqual(secret,saved.SecretHash);}
        var denied=await owner.GetAsync("/api/v1/orders");Assert.Equal(HttpStatusCode.Unauthorized,denied.StatusCode);Assert.Contains("application/problem+json",denied.Content.Headers.ContentType!.ToString());
        using var api=factory.Anonymous(); api.DefaultRequestHeaders.Authorization=new("Bearer",secret);
        Assert.Equal(HttpStatusCode.OK,(await api.GetAsync("/api/v1/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await api.GetAsync("/api/v1/licenses")).StatusCode);
        using var other=await factory.SignedIn("client-b");
        string otherPage=await other.GetStringAsync("/settings/api-keys");
        Assert.DoesNotContain("Automation",otherPage);
        Assert.Equal(HttpStatusCode.NotFound,(await Post(other,"/settings/api-keys/1/revoke",otherPage)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect,(await Post(owner,"/settings/api-keys/1/revoke",page)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await api.GetAsync("/api/v1/orders")).StatusCode);
    }
    [Fact]
    public async Task Api_filters_owners_checks_shared_eligibility_and_returns_explicit_money()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        int orderId; string licenseKey;
        await using(var db=database.Open()){
            var service=new PurchaseService(db);orderId=(await service.CreateOrderAsync("client-a",1))!.Value;await service.PayAsync("client-a",orderId);
            licenseKey=(await db.Licenses.SingleAsync()).LicenseKey;
        }
        await using var factory=new PurchaseWebFactory(database);
        var a=await Key(factory,"client-a",ApiKeyService.AllowedScopes);var b=await Key(factory,"client-b",ApiKeyService.AllowedScopes);
        using var client=factory.Anonymous();client.DefaultRequestHeaders.Authorization=new("Bearer",a.Secret);
        var orders=await client.GetStringAsync("/api/v1/orders");Assert.Contains("4700",orders);Assert.Contains("EUR",orders);Assert.DoesNotContain(licenseKey,orders);
        string licenses=await client.GetStringAsync("/api/v1/licenses");Assert.DoesNotContain(licenseKey,licenses);Assert.Contains("Eligible",licenses);
        Assert.Contains("true",await (await client.PostAsJsonAsync("/api/v1/licenses/validate",new{licenseKey})).Content.ReadAsStringAsync());
        client.DefaultRequestHeaders.Authorization=new("Bearer",b.Secret);
        Assert.Equal("{\"items\":[],\"page\":1,\"pageSize\":20,\"hasNext\":false}",await client.GetStringAsync("/api/v1/orders"));
        string foreign=await (await client.PostAsJsonAsync("/api/v1/licenses/validate",new{licenseKey})).Content.ReadAsStringAsync();
        string missing=await (await client.PostAsJsonAsync("/api/v1/licenses/validate",new{licenseKey="missing"})).Content.ReadAsStringAsync();Assert.Equal(missing,foreign);Assert.Contains("false",foreign);
        client.DefaultRequestHeaders.Authorization=new("Bearer",a.Secret);
        await using(var db=database.Open()){var license=await db.Licenses.SingleAsync();license.Suspend();await db.SaveChangesAsync();}
        Assert.Contains("false",await (await client.PostAsJsonAsync("/api/v1/licenses/validate",new{licenseKey})).Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest,(await client.GetAsync("/api/v1/catalog?pageSize=10000")).StatusCode);
        var notFound=await client.GetAsync("/api/v1/missing");Assert.Equal(HttpStatusCode.NotFound,notFound.StatusCode);Assert.Contains("application/problem+json",notFound.Content.Headers.ContentType!.ToString());
        var catalog=await client.GetStringAsync("/api/v1/catalog?currency=USD");Assert.Contains("\"price\":null",catalog);
        await using(var db=database.Open()){var user=await db.Users.SingleAsync(x=>x.Id=="client-a");user.LockoutEnd=DateTimeOffset.UtcNow.AddDays(1);await db.SaveChangesAsync();}
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/v1/licenses")).StatusCode);
    }
    [Fact]
    public async Task Expiry_and_rate_limit_are_enforced_across_keys_for_same_owner()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        var a=await Key(factory,"client-a","orders:read");var b=await Key(factory,"client-a","orders:read");
        using var client=factory.Anonymous();
        for(int i=0;i<60;i++){client.DefaultRequestHeaders.Authorization=new("Bearer",i%2==0?a.Secret:b.Secret);Assert.Equal(HttpStatusCode.OK,(await client.GetAsync("/api/v1/orders")).StatusCode);}
        var limited=await client.GetAsync("/api/v1/orders");Assert.Equal(HttpStatusCode.TooManyRequests,limited.StatusCode);Assert.Contains("application/problem+json",limited.Content.Headers.ContentType!.ToString());
        await using(var db=database.Open()){await db.Set<ApiKey>().ExecuteUpdateAsync(s=>s.SetProperty(x=>x.ExpiresAtUtc,DateTime.UtcNow.AddMinutes(-1)));}
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.GetAsync("/api/v1/orders")).StatusCode);
    }
}
