using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class CatalogTests
{
    [Fact]
    public async Task Catalog_filters_pages_and_archive_preserve_existing_license()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var db = database.Open();
        var catalog = new CatalogService(db);
        Assert.Single((await catalog.ListAsync(new() { Q="Shake", CategoryId=1, Compatibility="After", Sort="name" })).Items);
        Assert.True((await catalog.ListAsync(new() { PageSize=1 })).HasNext);
        Assert.Single((await catalog.ListAsync(new() { PageSize=1, Page=2 })).Items);
        var purchase = new PurchaseService(db);
        int order = (await purchase.CreateOrderAsync("client-a", 1))!.Value;
        await purchase.PayAsync("client-a", order);
        var products = new ProductAdminService(db, AuditTests.Audit(db));
        await products.ArchiveAsync(1, true);
        Assert.Null(await catalog.GetAsync(1));
        Assert.Null(await purchase.CreateOrderAsync("client-a", 1));
        Assert.NotNull(await purchase.GetLicenseAsync("client-a", (await db.Licenses.SingleAsync()).LicenseId));
        await products.ArchiveAsync(1, false);
        Assert.NotNull(await catalog.GetAsync(1));
        await new CategoryService(db, AuditTests.Audit(db)).SaveAsync(1, "unused", true);
        Assert.Empty((await catalog.ListAsync(new())).Items);
        Assert.Null(await purchase.GetCheckoutAsync(1));
    }

    [Fact]
    public async Task Admin_forms_enforce_role_csrf_validation_and_escape_product_text()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        using var client = await factory.SignedIn("client-a");
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/admin/products")).StatusCode);
        using var admin = await factory.SignedIn("client-b", true);
        var form = await admin.GetStringAsync("/admin/products/create");
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/admin/products/create", new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode);
        var response = await Post(admin,"/admin/products/create",form,("Name","<script>Test</script>"),("Price","8.99"),("CategoryId","1"),("Kind","LUT"),("Compatibility","AE 2025"),("CoverPath","/images/product-cover.svg"),("Description",""),("RequiredPlugins",""));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        int id;
        await using(var db=database.Open())
        {
            var product=await db.Products.SingleAsync(x=>x.Kind=="LUT");
            id=product.Id;
            Assert.Equal(8.99m,product.Price);
        }
        var page=await client.GetStringAsync($"/products/{id}");
        Assert.Contains("&lt;script&gt;", page);
        Assert.DoesNotContain("<script>Test</script>",page);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/Products?pageSize=101")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/Products?sort=unsafe")).StatusCode);
        var edited = await admin.GetStringAsync($"/admin/products/{id}/edit");
        Assert.Contains("AE 2025",edited);
        Assert.Equal(HttpStatusCode.Redirect,(await Post(admin,$"/admin/products/{id}/archive",edited)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync($"/products/{id}")).StatusCode);
    }
}
