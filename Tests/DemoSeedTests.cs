using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class DemoSeedTests
{
    [Fact]
    public async Task Seed_is_explicit_development_only_idempotent_and_has_real_private_zip()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();var services=scope.ServiceProvider;
        var environment=services.GetRequiredService<IHostEnvironment>();environment.EnvironmentName="Production";
        var seed=services.GetRequiredService<DemoSeedService>();
        await Assert.ThrowsAsync<InvalidOperationException>(()=>seed.RunAsync());
        environment.EnvironmentName="Development";services.GetRequiredService<IConfiguration>()["Demo:Password"]="Demo-"+Guid.NewGuid().ToString("N")+"!2";
        Assert.True(await seed.RunAsync());
        var db=services.GetRequiredService<AppDbContext>();int products=await db.Products.CountAsync();int orders=await db.Orders.CountAsync();
        var hashes=await db.Users.Where(x=>DemoSeedService.Emails.Contains(x.Email!)).Select(x=>x.PasswordHash).ToListAsync();
        Assert.False(await seed.RunAsync());Assert.Equal(products,await db.Products.CountAsync());Assert.Equal(orders,await db.Orders.CountAsync());
        Assert.Equal(hashes,await db.Users.Where(x=>DemoSeedService.Emails.Contains(x.Email!)).Select(x=>x.PasswordHash).ToListAsync());
        Assert.Equal(15,products);Assert.Equal(13,await db.ProductReleases.CountAsync());Assert.Equal(1,await db.ProductReleases.CountAsync(x=>x.Status==ReleaseStatus.Draft));
        var storage=services.GetRequiredService<IFileStorage>();foreach(var release in await db.ProductReleases.ToListAsync())Assert.True(await storage.VerifyAsync(release.StorageKey,release.SizeBytes,release.Sha256));
        Assert.Equal(2,await db.Users.CountAsync(x=>x.Id=="client-a"||x.Id=="client-b"));
    }
}
