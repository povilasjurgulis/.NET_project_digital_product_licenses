using System.Net;
using System.Text.RegularExpressions;
using LicenseManager.Web.Migrations;
using LicenseManager.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class MediaRevisionMigrationTests
{
    private const string BeforeMedia = "20261214003451_AddApiKeyRotation";
    private const string OriginalMedia = "20261214130203_AddPublicMediaAndExchangePricing";

    private static string Input(string html, string name)
    {
        string tag = Regex.Match(html, $"<input\\b[^>]*\\bname=\"{Regex.Escape(name)}\"[^>]*>").Value;
        Assert.NotEmpty(tag);
        return WebUtility.HtmlDecode(Regex.Match(tag, "value=\"([^\"]*)\"").Groups[1].Value);
    }

    private static async Task<HttpResponseMessage> Upload(HttpClient admin, string html, string revision, bool cover)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (name, value) in new[] {
            ("__RequestVerificationToken", Input(html, "__RequestVerificationToken")),
            ("Revision", revision), ("Cover", cover ? "true" : "false"),
            ("Title", cover ? "Cover fixture" : "Gallery fixture"), ("AltText", "Violet artwork"), ("Published", "false") })
            form.Add(new StringContent(value), name);
        string fixture = cover ? "preview.png" : "preview.gif";
        form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture))), "File", fixture);
        return await admin.PostAsync("/admin/products/7/media", form);
    }

    [Fact]
    public async Task Legacy_non_seeded_product_migrates_and_real_admin_form_uploads_cover_and_GIF_but_rejects_stale_revision()
    {
        await using var database = await PurchaseDatabase.CreateAsync(BeforeMedia);
        await using (var db = database.Open())
        {
            // Insert into the historical schema, before MediaRevision exists.
            for (int id = 7; id <= 11; id++)
                await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Products(Id,Name,Price,Description,IsArchived,RequiredPlugins,CoverPath) VALUES({id},{"Legacy product " + id},1000,'',0,'','/images/transitions.svg')");
            await db.GetService<IMigrator>().MigrateAsync(OriginalMedia);
            Assert.Equal("", (await db.Products.AsNoTracking().SingleAsync(x => x.Id == 7)).MediaRevision);
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Products SET MediaRevision={"\t\r\n "} WHERE Id=8");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Products SET MediaRevision={"already-current"} WHERE Id=9");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Products SET MediaRevision={"\u00a0\u2003\u2028"} WHERE Id=10");
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Products SET MediaRevision={" padded-current "} WHERE Id=11");
            await db.Database.MigrateAsync();
            var revisions = await db.Products.AsNoTracking().ToDictionaryAsync(x => x.Id, x => x.MediaRevision);
            Assert.All(revisions.Values, x => Assert.False(string.IsNullOrWhiteSpace(x)));
            Assert.Equal("already-current", revisions[9]); Assert.Equal(" padded-current ", revisions[11]);
            Assert.Equal("initial", revisions[1]);
            Assert.True(db.Model.FindEntityType(typeof(Product))!.FindProperty(nameof(Product.MediaRevision))!.IsConcurrencyToken);
        }
        await using var factory = new PurchaseWebFactory(database);
        using var admin = await factory.SignedIn("client-b", true);
        string page = await admin.GetStringAsync("/admin/products/7/media"), revision = Input(page, "Revision");
        Assert.False(string.IsNullOrWhiteSpace(revision));
        await using (var db = database.Open()) Assert.Equal((await db.Products.SingleAsync(x => x.Id == 7)).MediaRevision, revision);
        var cover = await Upload(admin, page, revision, true);
        Assert.Equal(HttpStatusCode.Redirect, cover.StatusCode);
        page = await admin.GetStringAsync(cover.Headers.Location!);
        string afterCover = Input(page, "Revision"); Assert.NotEqual(revision, afterCover);
        var gif = await Upload(admin, page, afterCover, false);
        Assert.Equal(HttpStatusCode.Redirect, gif.StatusCode);
        page = await admin.GetStringAsync(gif.Headers.Location!);
        string current = Input(page, "Revision"); Assert.NotEqual(afterCover, current);

        var stale = await Upload(admin, page, afterCover, false);
        Assert.Equal(HttpStatusCode.OK, stale.StatusCode);
        string rejected = await stale.Content.ReadAsStringAsync();
        Assert.Contains("Product media changed. Refresh and review it again.", rejected);
        Assert.Equal(afterCover, Input(rejected, "Revision")); // Never substitute the newest token after a rejected POST.
        var missing = await Upload(admin, page, "", false);
        Assert.Contains("The Revision field is required.", await missing.Content.ReadAsStringAsync());

        await using var verify = database.Open();
        Assert.Equal(current, (await verify.Products.SingleAsync(x => x.Id == 7)).MediaRevision);
        Assert.Equal("/images/transitions.svg", (await verify.Products.SingleAsync(x => x.Id == 7)).CoverPath);
        var items = await verify.Set<ProductMedia>().Where(x => x.ProductId == 7).ToListAsync();
        Assert.Equal(2, items.Count);
        Assert.Contains(items, x => x.IsCover && x.ContentType == "image/webp");
        Assert.Contains(items, x => !x.IsCover && x.ContentType == "image/gif");
        Assert.Equal(4, Directory.GetFiles(database.MediaPath).Length);
    }

    [Fact]
    public async Task Data_fix_handles_null_and_all_DotNet_whitespace_and_preserves_every_valid_token()
    {
        // The deployed column is NOT NULL; this also checks the defensive NULL repair for legacy schemas.
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        using (var command = connection.CreateCommand()) { command.CommandText = "CREATE TABLE Products(Id INTEGER PRIMARY KEY, MediaRevision TEXT NULL)"; await command.ExecuteNonQueryAsync(); }
        string whitespace = string.Concat(Enumerable.Range(0, char.MaxValue + 1).Select(x => (char)x).Where(char.IsWhiteSpace));
        string?[] values = [null, "", whitespace, "valid-token", " padded token ", "0"];
        for (int i = 0; i < values.Length; i++)
        {
            using var insert = connection.CreateCommand(); insert.CommandText = "INSERT INTO Products VALUES($id,$revision)";
            insert.Parameters.AddWithValue("$id", i); insert.Parameters.AddWithValue("$revision", (object?)values[i] ?? DBNull.Value); await insert.ExecuteNonQueryAsync();
        }
        string sql = Assert.IsType<SqlOperation>(Assert.Single(new BackfillProductMediaRevisions().UpOperations)).Sql;
        using var repair = connection.CreateCommand(); repair.CommandText = sql; Assert.Equal(3, await repair.ExecuteNonQueryAsync());
        using var read = connection.CreateCommand(); read.CommandText = "SELECT MediaRevision FROM Products ORDER BY Id";
        await using (var rows = await read.ExecuteReaderAsync())
            for (int i = 0; i < values.Length; i++) { Assert.True(await rows.ReadAsync()); string value = rows.GetString(0); if (i < 3) Assert.Matches("^[0-9a-f]{32}$", value); else Assert.Equal(values[i], value); }
        Assert.Equal(0, await repair.ExecuteNonQueryAsync());
    }

    [Fact]
    public async Task Newly_created_product_persists_and_renders_a_nonempty_media_revision()
    {
        await using var database = await PurchaseDatabase.CreateAsync(); int id;
        await using (var db = database.Open()) id = await new ProductAdminService(db, AuditTests.Audit(db)).CreateAsync(new() { Name = "New product", Price = 1m });
        await using var factory = new PurchaseWebFactory(database); using var admin = await factory.SignedIn("client-b", true);
        string actual = Input(await admin.GetStringAsync($"/admin/products/{id}/media"), "Revision"); Assert.False(string.IsNullOrWhiteSpace(actual));
        await using var verify = database.Open(); Assert.Equal((await verify.Products.SingleAsync(x => x.Id == id)).MediaRevision, actual);
    }
}
