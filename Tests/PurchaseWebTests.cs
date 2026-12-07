using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

[assembly: WebApplicationFactoryContentRoot("LicenseManager.Web", "../../../../LicenseManager.Web", "Program.cs", "0")]

namespace LicenseManager.Tests;

public class PurchaseWebTests
{
    [Fact]
    public async Task Anonymous_private_pages_redirect_to_identity_login()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        using var client = factory.Anonymous();
        foreach (string url in new[] { "/Orders/Checkout?productId=1", "/Orders", "/Orders/Details/1", "/Licenses", "/Licenses/Details/1" })
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Identity/Account/Login", response.Headers.Location!.OriginalString);
        }
    }

    [Fact]
    public async Task Checkout_create_pay_repeat_and_library_work_through_real_identity_and_antiforgery()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        using var client = await factory.SignedIn("client-a");
        string checkout = await client.GetStringAsync("/Orders/Checkout?productId=1");
        Assert.Contains("Mokėjimo imitacija – tikri pinigai nenuskaitomi", WebUtility.HtmlDecode(checkout));
        Assert.Contains("/Orders/Create", checkout);
        Assert.Contains("/Orders/Checkout?productId=1", await client.GetStringAsync("/Products"));
        await using (var verify = database.Open()) Assert.Empty(await verify.Orders.ToListAsync());

        var created = await Post(client, "/Orders/Create", checkout,
            ("productId", "1"), ("clientId", "client-b"), ("price", "0.01"), ("paymentStatus", "Paid"));
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);
        string url = created.Headers.Location!.OriginalString;
        int id;
        await using (var verify = database.Open())
        {
            var order = await verify.Orders.SingleAsync();
            id = order.OrderId;
            Assert.Equal("client-a", order.ClientId);
            Assert.Equal(OrderPaymentStatus.Pending, order.PaymentStatus);
            Assert.Equal(47m, (await verify.OrderItems.SingleAsync()).PriceAtTheTime);
            Assert.Empty(await verify.Licenses.ToListAsync());
        }
        string pending = await client.GetStringAsync(url);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Orders/Pay/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(client, $"/Orders/Pay/{id}", pending)).StatusCode);
        string key;
        int licenseId;
        await using (var verify = database.Open())
        {
            var license = await verify.Licenses.SingleAsync();
            key = license.LicenseKey;
            licenseId = license.LicenseId;
        }
        Assert.Equal(HttpStatusCode.Redirect, (await Post(client, $"/Orders/Pay/{id}", pending)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Post(client, $"/Orders/Cancel/{id}", pending)).StatusCode);
        string paid = await client.GetStringAsync(url);
        Assert.Contains(key, paid);
        Assert.DoesNotContain("Imituoti apmokėjimą</button>", paid);
        Assert.Contains($"/Licenses/Details/{licenseId}", await client.GetStringAsync("/Licenses"));
        Assert.Contains(key, await client.GetStringAsync($"/Licenses/Details/{licenseId}"));
        await using (var verify = database.Open())
        {
            Assert.Equal(key, (await verify.Licenses.SingleAsync()).LicenseKey);
            Assert.Equal(OrderPaymentStatus.Paid, (await verify.Orders.SingleAsync()).PaymentStatus);
        }

        using var other = await factory.SignedIn("client-b");
        string otherForm = await other.GetStringAsync("/Orders/Checkout?productId=1");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Licenses/Details/{licenseId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, $"/Orders/Pay/{id}", otherForm)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, $"/Orders/Cancel/{id}", otherForm)).StatusCode);
        Assert.DoesNotContain(key, await other.GetStringAsync("/Licenses"));
        Assert.DoesNotContain($"/Orders/Details/{id}", await other.GetStringAsync("/Orders"));
    }

    [Fact]
    public async Task Cancel_repeat_and_attempted_payment_leave_no_license()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        using var client = await factory.SignedIn("client-a");
        string checkout = await client.GetStringAsync("/Orders/Checkout?productId=2");
        var created = await Post(client, "/Orders/Create", checkout, ("productId", "2"));
        string pending = await client.GetStringAsync(created.Headers.Location!);
        int id;
        await using (var verify = database.Open()) id = (await verify.Orders.SingleAsync()).OrderId;
        foreach (string action in new[] { "Cancel", "Cancel", "Pay" })
            Assert.Equal(HttpStatusCode.Redirect, (await Post(client, $"/Orders/{action}/{id}", pending)).StatusCode);
        await using var context = database.Open();
        Assert.Equal(OrderPaymentStatus.Cancelled, (await context.Orders.SingleAsync()).PaymentStatus);
        Assert.Empty(await context.Licenses.ToListAsync());
    }

    [Fact]
    public async Task Mutations_require_antiforgery_and_invalid_filters_are_rejected()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        using var client = await factory.SignedIn("client-a");
        foreach (string action in new[] { "Create", "Pay/1", "Cancel/1" })
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.PostAsync($"/Orders/{action}", new FormUrlEncodedContent(new[] { KeyValuePair.Create("productId", "1") }))).StatusCode);
        foreach (string url in new[] { "/Orders?page=0", "/Orders?page=1000001", "/Orders?status=99", "/Licenses?page=-1", "/Licenses?isActive=invalid", "/Licenses?search=" + new string('a', 101) })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/Orders/Checkout?productId=99999")).StatusCode);
        string form = await client.GetStringAsync("/Orders/Checkout?productId=1");
        Assert.Equal(HttpStatusCode.BadRequest, (await Post(client, "/Orders/Create", form, ("productId", "-1"))).StatusCode);
        await using var context = database.Open();
        Assert.Empty(await context.Orders.ToListAsync());
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string url, string html, params (string Key, string Value)[] fields)
    {
        var values = fields.Select(field => KeyValuePair.Create(field.Key, field.Value)).ToList();
        var input = Regex.Match(html, "<input[^>]*name=\"__RequestVerificationToken\"[^>]*>").Value;
        var token = Regex.Match(input, "value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token));
        values.Add(KeyValuePair.Create("__RequestVerificationToken", WebUtility.HtmlDecode(token)));
        return client.PostAsync(url, new FormUrlEncodedContent(values));
    }

    private sealed class PurchaseWebFactory(PurchaseDatabase database) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureLogging(logging => logging.ClearProviders());
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
                services.AddDbContext<AppDbContext>(options => options.UseSqlite(database.ConnectionString));
                services.AddDataProtection().UseEphemeralDataProtectionProvider();
            });
        }

        public HttpClient Anonymous() => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost")
        });

        public async Task<HttpClient> SignedIn(string id)
        {
            // Slaptažodis tik šio testo atmintyje; naudojama tikra Identity cookie schema.
            string password = $"Test!{Guid.NewGuid():N}aA1";
            using (var scope = Services.CreateScope())
            {
                var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
                var user = await users.FindByIdAsync(id);
                var result = await users.AddPasswordAsync(user!, password);
                Assert.True(result.Succeeded);
            }
            var client = Anonymous();
            string login = await client.GetStringAsync("/Identity/Account/Login");
            var response = await Post(client, "/Identity/Account/Login", login,
                ("Input.Email", $"{id}@example.test"), ("Input.Password", password));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            return client;
        }
    }
}
