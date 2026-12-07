using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class ReleaseTests
{
    internal static byte[] Zip()
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            var entry=zip.CreateEntry("demo.txt");
            entry.LastWriteTime=new DateTimeOffset(2000,1,1,0,0,0,TimeSpan.Zero);
            using var text=new StreamWriter(entry.Open());
            text.Write("Saugus demonstracinis turinys.");
        }
        return buffer.ToArray();
    }
    internal static ReleaseForm Form(string version="1.0") => new()
    {
        VersionLabel=version, Changelog="Testo versija", File=new FormFile(new MemoryStream(Zip()),0,Zip().Length,"File","demo.zip")
    };
    internal static ReleaseService Service(AppDbContext db,IFileStorage storage) => new(db,storage,AuditTests.Audit(db),TimeProvider.System,NullLogger<ReleaseService>.Instance);

    [Fact]
    public async Task Private_upload_hash_publish_archive_and_duplicate_cleanup_work()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();
        var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var db=database.Open();
        var releases=Service(db,storage);
        int id=await releases.UploadAsync(1,Form());
        var release=(await releases.GetAsync(id))!;
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Zip())),release.Sha256);
        Assert.Empty((await releases.PublicAsync(1,new())).Items);
        await releases.ChangeAsync(id,"Publish");
        Assert.Single((await releases.PublicAsync(1,new())).Items);
        await Assert.ThrowsAsync<BusinessException>(()=>releases.ChangeAsync(id,"Edit",Form("2.0")));
        await Assert.ThrowsAsync<DbUpdateException>(()=>releases.UploadAsync(1,Form()));
        Assert.Single(Directory.GetFiles(database.StoragePath));
        db.ChangeTracker.Clear();
        await releases.ChangeAsync(id,"Archive");
        Assert.Empty((await releases.PublicAsync(1,new())).Items);
    }

    [Fact]
    public async Task Missing_file_cannot_publish_and_bad_zip_size_or_key_are_rejected()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var factory=new PurchaseWebFactory(database);
        using var scope=factory.Services.CreateScope();
        var storage=scope.ServiceProvider.GetRequiredService<IFileStorage>();
        await using var db=database.Open();
        var releases=Service(db,storage);
        int id=await releases.UploadAsync(1,Form());
        storage.Delete((await releases.GetAsync(id))!.StorageKey);
        await Assert.ThrowsAsync<BusinessException>(()=>releases.ChangeAsync(id,"Publish"));
        await Assert.ThrowsAsync<BusinessException>(()=>storage.StoreAsync(new MemoryStream(new byte[8]),"renamed.zip"));
        await Assert.ThrowsAsync<BusinessException>(()=>storage.StoreAsync(new MemoryStream(Zip()),"bad.exe"));
        Assert.Throws<BusinessException>(()=>storage.TryOpen("../demo.zip"));
        var tiny=new LocalFileStorage(Options.Create(new FileStorageOptions {RootPath=database.StoragePath,MaxUploadBytes=8}),factory.Services.GetRequiredService<IWebHostEnvironment>());
        await Assert.ThrowsAsync<BusinessException>(()=>tiny.StoreAsync(new MemoryStream(Zip()),"big.zip"));
        Assert.Empty(Directory.GetFiles(database.StoragePath));
    }

    [Fact]
    public async Task Admin_can_upload_publish_and_public_history_does_not_expose_storage()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using var factory=new PurchaseWebFactory(database);
        using var client=await factory.SignedIn("client-a");
        Assert.Equal(HttpStatusCode.Redirect,(await client.GetAsync("/admin/products/1/releases/create")).StatusCode);
        using var admin=await factory.SignedIn("client-b",true);
        string form=await admin.GetStringAsync("/admin/products/1/releases/create");
        var input=Regex.Match(form,"<input[^>]*name=\"__RequestVerificationToken\"[^>]*>").Value;
        string token=WebUtility.HtmlDecode(Regex.Match(input,"value=\"([^\"]+)\"").Groups[1].Value);
        using var content=new MultipartFormDataContent();
        content.Add(new StringContent(token),"__RequestVerificationToken");
        content.Add(new StringContent("1.0"),"VersionLabel");
        content.Add(new StringContent(""),"Changelog");
        content.Add(new ByteArrayContent(Zip()),"File","demo.zip");
        Assert.Equal(HttpStatusCode.Redirect,(await admin.PostAsync("/admin/products/1/releases/create",content)).StatusCode);
        int id; string key;
        await using(var db=database.Open()) {var r=await db.ProductReleases.SingleAsync();id=r.Id;key=r.StorageKey;}
        string list=await admin.GetStringAsync("/admin/products/1/releases");
        Assert.Equal(HttpStatusCode.Redirect,(await Post(admin,$"/admin/releases/{id}/publish",list)).StatusCode);
        string history=await client.GetStringAsync("/products/1/releases");
        Assert.Contains("1.0",history); Assert.DoesNotContain(key,history); Assert.DoesNotContain(database.StoragePath,history);
        Assert.Equal(HttpStatusCode.NotFound,(await client.GetAsync("/"+key)).StatusCode);
    }
}
