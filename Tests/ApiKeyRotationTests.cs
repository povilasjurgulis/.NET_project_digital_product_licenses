using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class ApiKeyRotationTests
{
    private static ApiKeyService Service(AppDbContext db,TimeProvider clock)=>new(db,new AccountAccess(db,clock),clock,AuditTests.Audit(db));
    [Fact]
    public async Task Rotation_reduces_scopes_bounds_overlap_and_audits_without_secrets()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=new LicenseManagementTests.FixedClock(new DateTimeOffset(2030,1,1,0,0,0,TimeSpan.Zero));var service=Service(db,clock);
        var original=await service.CreateAsync("client-a",new(){Name="Integration",Scopes=["orders:read","licenses:read"]});DateTime expiry=original.Metadata.ExpiresAtUtc;
        await Assert.ThrowsAsync<BusinessException>(()=>service.RotateAsync("client-b",original.Metadata.Id,new(){Name="Foreign",Scopes=["orders:read"]}));
        await Assert.ThrowsAsync<BusinessException>(()=>service.RotateAsync("client-a",original.Metadata.Id,new(){Name="Escalated",Scopes=["licenses:validate"]}));
        var replacement=await service.RotateAsync("client-a",original.Metadata.Id,new(){Name="Reduced",Scopes=["orders:read"],OverlapMinutes=15});
        Assert.NotEqual(original.Secret,replacement.Secret);Assert.Equal(expiry,replacement.Metadata.ExpiresAtUtc);Assert.Equal("orders:read",replacement.Metadata.Scopes);
        Assert.NotNull(await service.AuthenticateAsync(original.Secret));Assert.NotNull(await service.AuthenticateAsync(replacement.Secret));
        await Assert.ThrowsAsync<BusinessException>(()=>service.RotateAsync("client-a",original.Metadata.Id,new(){Name="Repeated",Scopes=["orders:read"]}));
        clock.Now=clock.Now.AddMinutes(15);Assert.Null(await service.AuthenticateAsync(original.Secret));Assert.NotNull(await service.AuthenticateAsync(replacement.Secret));
        string audit=string.Join(' ',await db.AuditEntries.Select(x=>x.After).ToListAsync());Assert.DoesNotContain(original.Secret,audit);Assert.DoesNotContain(replacement.Secret,audit);
        await Assert.ThrowsAsync<BusinessException>(()=>service.RevokeAllAsync("client-a",false));Assert.Equal(2,await service.RevokeAllAsync("client-a",true));Assert.Null(await service.AuthenticateAsync(replacement.Secret));
    }
    [Fact]
    public async Task Immediate_rotation_and_revoke_all_http_require_owner_csrf_and_confirmation()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var owner=await factory.SignedIn("client-a");using var other=await factory.SignedIn("client-b");
        string index=await owner.GetStringAsync("/settings/api-keys");await Post(owner,"/settings/api-keys",index,("Name","Rotate me"),("ValidDays","30"),("Scopes","orders:read"));
        string form=await owner.GetStringAsync("/settings/api-keys/1/rotate");Assert.Contains("Revoke immediately",form);Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync("/settings/api-keys/1/rotate")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsync("/settings/api-keys/1/rotate",new FormUrlEncodedContent([]))).StatusCode);
        var rotated=await Post(owner,"/settings/api-keys/1/rotate",form,("Name","Replacement"),("Scopes","orders:read"),("OverlapMinutes","0"));string once=await rotated.Content.ReadAsStringAsync();Assert.Contains("apiSecret",once);
        await using(var db=database.Open()){var old=await db.Set<ApiKey>().SingleAsync(x=>x.Id==1);Assert.NotNull(old.RevokedAtUtc);Assert.Equal(1,(await db.Set<ApiKey>().SingleAsync(x=>x.Id==2)).ReplacesKeyId);}
        Assert.Contains("Replacement",await owner.GetStringAsync("/settings/api-keys"));
        string confirm=await owner.GetStringAsync("/settings/api-keys/revoke-all");await Post(owner,"/settings/api-keys/revoke-all",confirm,("confirmed","false"));
        await using(var db=database.Open())Assert.Null((await db.Set<ApiKey>().SingleAsync(x=>x.Id==2)).RevokedAtUtc);
        await Post(owner,"/settings/api-keys/revoke-all",confirm,("confirmed","true"));await using(var db=database.Open())Assert.All(await db.Set<ApiKey>().ToListAsync(),x=>Assert.NotNull(x.RevokedAtUtc));
    }
}
