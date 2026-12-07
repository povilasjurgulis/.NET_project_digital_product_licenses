using System.IO.Compression;
using System.Net;
using System.Text.RegularExpressions;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class LibraryTests
{
    [Fact]
    public async Task Library_downloads_latest_published_zip_without_a_version_field_and_reset_allows_another_transfer()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        int license, latest, draft;
        byte[] expected = DifferentZip();
        using (var scope = factory.Services.CreateScope())
        {
            var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
            await using var db = database.Open();
            Assert.False(db.Database.HasPendingModelChanges());
            (license, _) = await DownloadTests.Prepare(db, storage);
            var releases = ReleaseTests.Service(db, storage);
            var form = ReleaseTests.Form("0.1");
            form.File = new FormFile(new MemoryStream(expected), 0, expected.Length, "File", "latest.zip");
            latest = await releases.UploadAsync(1, form);
            await releases.ChangeAsync(latest, "Publish");
            draft = await releases.UploadAsync(1, ReleaseTests.Form("999-draft"));
            int archived = await releases.UploadAsync(1, ReleaseTests.Form("1000-archived"));
            await releases.ChangeAsync(archived, "Publish");
            await releases.ChangeAsync(archived, "Archive");
        }
        using var client = await factory.SignedIn("client-a");
        string page = await client.GetStringAsync("/Licenses?search=Shake&isActive=true");
        Assert.Contains("My Library", page);
        Assert.Contains("Remaining downloads: <strong>1</strong>", page);
        Assert.Contains($"action=\"/licenses/{license}/download-tickets\"", page);
        Assert.Contains("Download ZIP", page);
        Assert.DoesNotContain("aria-label=\"Library pages\"", page);
        await client.GetStringAsync($"/Licenses/Details/{license}");
        await using (var db = database.Open())
        {
            Assert.Empty(await db.DownloadTickets.ToListAsync());
            Assert.Equal(0, (await db.Licenses.SingleAsync()).DownloadCount);
            Assert.Equal(ReleaseStatus.Draft, (await db.ProductReleases.FindAsync(draft))!.Status);
        }
        string action = $"/licenses/{license}/download-tickets";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(action, new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);
        var issued = await Post(client, action, page, ("fromLibrary", "true"));
        Assert.Equal(HttpStatusCode.Redirect, issued.StatusCode);
        var response = await client.GetAsync(issued.Headers.Location!);
        Assert.Equal(expected, await response.Content.ReadAsByteArrayAsync());
        await using (var db = database.Open()) Assert.Equal(latest, (await db.DownloadTickets.SingleAsync()).ProductReleaseId);
        var denied = await Post(client, action, page, ("fromLibrary", "true"));
        Assert.Equal("/Licenses", denied.Headers.Location!.OriginalString);
        Assert.Contains("Download limit reached.", await client.GetStringAsync("/Licenses"));
        await using (var db = database.Open())
        {
            Assert.Equal(1, (await db.Licenses.SingleAsync()).DownloadCount);
            Assert.True(await db.DownloadAttempts.AnyAsync(x => x.Result == DownloadResult.LimitReached));
        }
        using var admin = await factory.SignedIn("client-b", true);
        string adminPage = await admin.GetStringAsync($"/admin/licenses/{license}");
        await Post(admin, $"/admin/licenses/{license}/reset-downloads", adminPage, ("Reason", "Customer request"));
        page = await client.GetStringAsync("/Licenses");
        var again = await Post(client, action, page, ("fromLibrary", "true"));
        Assert.Equal(expected, await (await client.GetAsync(again.Headers.Location!)).Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("draft", "No published release yet.")]
    [InlineData("none", "No published release yet.")]
    [InlineData("suspended", "License suspended.")]
    [InlineData("expired", "License expired.")]
    [InlineData("limit", "Download limit reached.")]
    public async Task Library_and_details_share_short_reasons_and_denied_posts_preserve_quota(string state, string reason)
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        int license;
        using (var scope = factory.Services.CreateScope())
        {
            await using var db = database.Open();
            var storage = scope.ServiceProvider.GetRequiredService<IFileStorage>();
            var ids = await DownloadTests.Prepare(db, storage);
            license = ids.License;
            var row = await db.Licenses.SingleAsync();
            if (state == "suspended") row.Suspend();
            if (state == "expired") row.ChangeExpiry(DateTime.UtcNow.AddMinutes(-1));
            if (state == "limit") row.ChangeDownloadLimit(0);
            await db.SaveChangesAsync();
            if (state is "none" or "draft") await ReleaseTests.Service(db, storage).ChangeAsync(ids.Release, "Archive");
            if (state == "draft") await ReleaseTests.Service(db, storage).UploadAsync(1, ReleaseTests.Form("new-draft"));
        }
        using var client = await factory.SignedIn("client-a");
        string library = await client.GetStringAsync("/Licenses");
        string details = await client.GetStringAsync($"/Licenses/Details/{license}");
        Assert.Contains(reason, library); Assert.Contains(reason, details);
        Assert.Matches("<button[^>]*disabled[^>]*>Download ZIP</button>", library);
        var result = await Post(client, $"/licenses/{license}/download-tickets", library, ("fromLibrary", "true"));
        Assert.Equal(HttpStatusCode.Redirect, result.StatusCode);
        await using var verify = database.Open();
        Assert.Equal(0, (await verify.Licenses.SingleAsync()).DownloadCount);
        Assert.Empty(await verify.DownloadTickets.ToListAsync());
        Assert.DoesNotContain(await verify.ProductReleases.ToListAsync(), x => x.VersionLabel == "new-draft" && x.Status != ReleaseStatus.Draft);
    }

    [Fact]
    public async Task Admin_has_no_owner_bypass_and_library_keeps_stored_content_and_english_navigation()
    {
        await using var database = await PurchaseDatabase.CreateAsync();
        await using var factory = new PurchaseWebFactory(database);
        int license;
        using (var scope = factory.Services.CreateScope())
        {
            await using var db = database.Open();
            (license, _) = await DownloadTests.Prepare(db, scope.ServiceProvider.GetRequiredService<IFileStorage>());
            (await db.Products.FindAsync(1))!.Name = "Lietuviškas produktas";
            await db.SaveChangesAsync();
        }
        using var owner = await factory.SignedIn("client-a");
        string page = await owner.GetStringAsync("/Licenses");
        Assert.Contains("Lietuviškas produktas", WebUtility.HtmlDecode(page));
        Assert.Contains("License details", page); Assert.Contains("Order details", page); Assert.Contains("View versions", page);
        Assert.Contains("Account settings", page); Assert.Contains("Download History", page); Assert.Contains("Sign out", page);
        Assert.Contains("aria-current=\"page\"", page); Assert.Contains("<html lang=\"en\"", page);
        using var other = await factory.SignedIn("client-b", true);
        string otherPage = await other.GetStringAsync("/Licenses");
        Assert.DoesNotContain("Lietuviškas produktas", WebUtility.HtmlDecode(otherPage));
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/Licenses/Details/{license}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Post(other, $"/licenses/{license}/download-tickets", otherPage)).StatusCode);
        var ticket = await Post(owner, $"/licenses/{license}/download-tickets", page);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(ticket.Headers.Location!)).StatusCode);
        await using var verify = database.Open();
        Assert.Equal(0, (await verify.Licenses.SingleAsync()).DownloadCount);
    }

    private static byte[] DifferentZip()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(zip.CreateEntry("latest.txt").Open())) writer.Write("The latest published ZIP.");
        return buffer.ToArray();
    }
}
