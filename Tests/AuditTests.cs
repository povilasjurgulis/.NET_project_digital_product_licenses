using System.Net;
using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class AuditTests
{
    internal static AuditService Audit(AppDbContext db) => new(db, new HttpContextAccessor
    {
        HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "test-admin") }, "test")) }
    }, TimeProvider.System);

    [Fact]
    public async Task Product_and_audit_commit_together_and_audit_failure_rolls_back_product()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using (var db = database.Open())
        {
            int id = await new ProductAdminService(db, Audit(db)).CreateAsync(new() { Name = "Test", Price = 3m });
            var entry = await db.AuditEntries.SingleAsync();
            Assert.Equal(id.ToString(), entry.EntityId);
            Assert.Equal("test-admin", entry.ActorUserId);
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailAudit BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'test'); END;");
            await Assert.ThrowsAsync<DbUpdateException>(() => new ProductAdminService(db, Audit(db)).CreateAsync(new() { Name = "Rollback", Price = 3m }));
        }
        await using var verify = database.Open();
        Assert.False(await verify.Products.AnyAsync(x => x.Name == "Rollback"));
        Assert.Single(await verify.AuditEntries.ToListAsync());
    }

    [Fact]
    public async Task Audit_is_admin_only_and_cli_role_assignment_is_audited_once()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        using var client = await factory.SignedIn("client-a");
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/admin/audit")).StatusCode);
        await AdminSetup.AssignAsync(factory.Services, "client-b@example.test");
        await AdminSetup.AssignAsync(factory.Services, "client-b@example.test");
        using var admin = await factory.SignedIn("client-b");
        Assert.Contains("Role.AdminAssigned", await admin.GetStringAsync("/admin/audit"));
        await using var db = database.Open();
        var entry = Assert.Single(await db.AuditEntries.ToListAsync());
        Assert.Equal("System:AdminSetup", entry.ActorUserId);
    }
}
