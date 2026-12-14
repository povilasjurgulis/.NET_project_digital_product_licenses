using System.Net;
using System.Text.RegularExpressions;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using static LicenseManager.Tests.PurchaseWebTests;
namespace LicenseManager.Tests;
public class PublicMediaTests
{
    internal static byte[] Image(SKEncodedImageFormat format=SKEncodedImageFormat.Png){using var bitmap=new SKBitmap(32,20);using(var canvas=new SKCanvas(bitmap))canvas.Clear(new SKColor(139,92,246));using var image=SKImage.FromBitmap(bitmap);using var encoded=image.Encode(format,90);return encoded.ToArray();}
    internal static IFormFile Upload(byte[] bytes,string name="untrusted.dat",long? length=null)=>new FormFile(new MemoryStream(bytes),0,length??bytes.Length,"File",name){Headers=new HeaderDictionary(),ContentType="application/octet-stream"};
    private static ProductMediaService Service(AppDbContext db,PublicMediaStorage storage)=>new(db,storage,AuditTests.Audit(db),NullLogger<ProductMediaService>.Instance);
    internal static async Task<MediaForm> Form(AppDbContext db,bool cover=false,int? id=null,bool published=false,IFormFile? file=null)=>new(){Revision=(await db.Products.AsNoTracking().SingleAsync(x=>x.Id==1)).MediaRevision,Cover=cover,Id=id,Title="Preview",AltText="Violet artwork",Published=published,File=file};
    [Fact]
    public async Task Cover_draft_publication_replacement_removal_and_unrelated_edits_preserve_current_cover()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<PublicMediaStorage>();await using var db=database.Open();var service=Service(db,storage);
        var product=await db.Products.SingleAsync(x=>x.Id==1);product.CoverPath="/images/transitions.svg";await db.SaveChangesAsync();
        var products=new ProductAdminService(db,AuditTests.Audit(db));var edit=(await products.GetFormAsync(1))!;edit.Name="Renamed";edit.Compatibility=null;await products.UpdateAsync(1,edit);Assert.Equal("/images/transitions.svg",product.CoverPath);Assert.Equal("",product.Compatibility);
        await service.SaveAsync(1,await Form(db,true,file:Upload(Image())));Assert.Equal("/images/transitions.svg",product.CoverPath);var draft=await db.Set<ProductMedia>().SingleAsync();Assert.Null(await service.FindAsync(draft.Id,false));Assert.NotNull(await service.FindAsync(draft.Id,true));
        await service.SaveAsync(1,await Form(db,true,draft.Id,true));Assert.Equal($"/media/{draft.Id}",product.CoverPath);string oldKey=draft.StorageKey;
        await service.SaveAsync(1,await Form(db,true,published:true,file:Upload(Image(SKEncodedImageFormat.Jpeg))));var replacement=await db.Set<ProductMedia>().SingleAsync();Assert.NotEqual(draft.Id,replacement.Id);Assert.Null(storage.Open(oldKey));
        edit=(await products.GetFormAsync(1))!;edit.Description="Unrelated change";await products.UpdateAsync(1,edit);Assert.Equal($"/media/{replacement.Id}",product.CoverPath);
        await service.RemoveAsync(1,replacement.Id,product.MediaRevision);Assert.Equal("/images/product-cover.svg",product.CoverPath);Assert.Empty(await db.Set<ProductMedia>().ToListAsync());Assert.Empty(Directory.GetFiles(database.MediaPath));
    }
    [Theory]
    [InlineData("preview.gif","image/gif")][InlineData("preview.mp4","video/mp4")][InlineData("preview.webm","video/webm")]
    public async Task Gallery_accepts_valid_containers_and_orders_replaces_and_removes(string fixture,string contentType)
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<PublicMediaStorage>();await using var db=database.Open();var service=Service(db,storage);
        await service.SaveAsync(1,await Form(db,file:Upload(await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory,"Fixtures",fixture))),published:true));var first=await db.Set<ProductMedia>().SingleAsync();Assert.Equal(contentType,first.ContentType);
        await service.SaveAsync(1,await Form(db,file:Upload(Image(SKEncodedImageFormat.Webp)),published:true));int second=await db.Set<ProductMedia>().MaxAsync(x=>x.Id);
        await service.MoveAsync(1,second,(await db.Products.AsNoTracking().SingleAsync(x=>x.Id==1)).MediaRevision,true);Assert.Equal(second,(await service.PublicAsync(1))[0].Id);
        string key=first.StorageKey;await service.SaveAsync(1,await Form(db,id:first.Id,file:Upload(Image()),published:true));Assert.Null(storage.Open(key));Assert.Equal("image/webp",(await service.FindAsync(first.Id,false))!.ContentType);
        await service.RemoveAsync(1,second,(await db.Products.AsNoTracking().SingleAsync(x=>x.Id==1)).MediaRevision);Assert.Single(await service.PublicAsync(1));
    }
    [Theory]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg'></svg>")][InlineData("<html>bad</html>")][InlineData("MZfake executable")][InlineData("GIF89a")]
    public async Task Unsupported_and_malformed_files_never_leave_files_or_records(string text)
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<PublicMediaStorage>();await using var db=database.Open();
        var invalid=await Form(db,file:Upload(System.Text.Encoding.UTF8.GetBytes(text)));await Assert.ThrowsAsync<BusinessException>(()=>Service(db,storage).SaveAsync(1,invalid));Assert.Empty(await db.Set<ProductMedia>().ToListAsync());if(Directory.Exists(database.MediaPath))Assert.Empty(Directory.GetFiles(database.MediaPath));
    }
    [Fact]
    public async Task Size_dimensions_cover_rules_gallery_count_and_stale_mutations_are_bounded()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<PublicMediaStorage>();await using var db=database.Open();var service=Service(db,storage);
        await Assert.ThrowsAsync<BusinessException>(()=>storage.StoreAsync(Upload(Image(),length:10*1024*1024+1),true));await Assert.ThrowsAsync<BusinessException>(()=>storage.StoreAsync(Upload(Image(),length:101*1024*1024),false));
        await Assert.ThrowsAsync<BusinessException>(()=>storage.StoreAsync(Upload(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Fixtures","preview.gif"))),true));
        foreach(string fixture in new[]{"preview.mp4","preview.webm"})await Assert.ThrowsAsync<BusinessException>(()=>storage.StoreAsync(Upload(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Fixtures",fixture))[..20]),false));
        byte[] giant=Image();System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(giant.AsSpan(16,4),9000);await Assert.ThrowsAsync<BusinessException>(()=>storage.StoreAsync(Upload(giant),true));
        var stale=await Form(db,file:Upload(Image()));for(int i=0;i<10;i++)await service.SaveAsync(1,await Form(db,file:Upload(Image())));
        await Assert.ThrowsAsync<BusinessException>(()=>service.SaveAsync(1,stale));var eleventh=await Form(db,file:Upload(Image()));await Assert.ThrowsAsync<BusinessException>(()=>service.SaveAsync(1,eleventh));Assert.Equal(10,await db.Set<ProductMedia>().CountAsync());Assert.Equal(20,Directory.GetFiles(database.MediaPath).Length);
    }
    [Fact]
    public async Task Failed_save_cleans_new_upload_and_keeps_old_files_and_references()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<PublicMediaStorage>();int id;string key;
        await using(var db=database.Open()){var service=Service(db,storage);await service.SaveAsync(1,await Form(db,true,published:true,file:Upload(Image())));var row=await db.Set<ProductMedia>().SingleAsync();id=row.Id;key=row.StorageKey;await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailMediaAudit BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT, 'test'); END;");}
        await using(var db=database.Open()){var form=await Form(db,true,id,true,Upload(Image(SKEncodedImageFormat.Jpeg)));await Assert.ThrowsAsync<DbUpdateException>(()=>Service(db,storage).SaveAsync(1,form));}
        await using(var verify=database.Open()){Assert.Equal(key,(await verify.Set<ProductMedia>().SingleAsync()).StorageKey);Assert.Equal($"/media/{id}",(await verify.Products.SingleAsync(x=>x.Id==1)).CoverPath);using var old=storage.Open(key);Assert.NotNull(old);Assert.Equal(2,Directory.GetFiles(database.MediaPath).Length);}
    }
    [Fact]
    public async Task Referenced_files_survive_removal_and_independent_media_updates_reject_stale_versions()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<PublicMediaStorage>();string revision;
        await using(var db=database.Open())revision=(await db.Products.SingleAsync(x=>x.Id==1)).MediaRevision;
        async Task<bool> Save(){await using var db=database.Open();var form=await Form(db,file:Upload(Image()));form.Revision=revision;try{await Service(db,storage).SaveAsync(1,form);return true;}catch(BusinessException){return false;}}
        var results=await Task.WhenAll(Task.Run(Save),Task.Run(Save));Assert.Single(results,x=>x);Assert.Equal(2,Directory.GetFiles(database.MediaPath).Length);
        await using(var db=database.Open()){
            var row=await db.Set<ProductMedia>().SingleAsync();var copy=new ProductMedia{ProductId=1,StorageKey=row.StorageKey,PosterKey=row.PosterKey,ContentType=row.ContentType,Title="Shared reference"};db.Add(copy);await db.SaveChangesAsync();
            await Service(db,storage).RemoveAsync(1,row.Id,(await db.Products.SingleAsync(x=>x.Id==1)).MediaRevision);using var file=storage.Open(copy.StorageKey);Assert.NotNull(file);
        }
    }
    private static async Task<HttpResponseMessage> Multipart(HttpClient client,string html,byte[] bytes,string revision)
    {
        string token=WebUtility.HtmlDecode(Regex.Match(Regex.Match(html,"<input[^>]*name=\"__RequestVerificationToken\"[^>]*>").Value,"value=\"([^\"]+)\"").Groups[1].Value);
        using var form=new MultipartFormDataContent();foreach(var pair in new[]{("__RequestVerificationToken",token),("Revision",revision),("Title","Uploaded"),("AltText","Test image"),("Published","false")})form.Add(new StringContent(pair.Item2),pair.Item1);form.Add(new ByteArrayContent(bytes),"File","not-trusted.svg");return await client.PostAsync("/admin/products/1/media",form);
    }
    [Fact]
    public async Task Http_media_permissions_publication_nosniff_ranges_and_preview_quota_are_separate_from_private_ZIPs()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);using var admin=await factory.SignedIn("client-b",true);using var customer=await factory.SignedIn("client-a");using var anonymous=factory.Anonymous();
        string page=await admin.GetStringAsync("/admin/products/1/media");string revision;await using(var db=database.Open())revision=(await db.Products.SingleAsync(x=>x.Id==1)).MediaRevision;
        Assert.Equal(HttpStatusCode.Redirect,(await Multipart(customer,page,Image(),revision)).StatusCode);Assert.Equal(HttpStatusCode.BadRequest,(await admin.PostAsync("/admin/products/1/media",new MultipartFormDataContent())).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect,(await Multipart(admin,page,Image(),revision)).StatusCode);int id;using var scope=factory.Services.CreateScope();var storage=scope.ServiceProvider.GetRequiredService<PublicMediaStorage>();
        await using(var db=database.Open()){id=(await db.Set<ProductMedia>().SingleAsync()).Id;var purchase=new PurchaseService(db);int order=(await purchase.CreateOrderAsync("client-a",1))!.Value;await purchase.PayAsync("client-a",order);}
        Assert.Equal(HttpStatusCode.NotFound,(await anonymous.GetAsync($"/media/{id}")).StatusCode);Assert.Equal(HttpStatusCode.Redirect,(await customer.GetAsync($"/admin/product-media/{id}/preview")).StatusCode);Assert.Equal(HttpStatusCode.OK,(await admin.GetAsync($"/admin/product-media/{id}/preview")).StatusCode);
        await using(var db=database.Open()){await Service(db,storage).SaveAsync(1,await Form(db,id:id,published:true));await Service(db,storage).SaveAsync(1,await Form(db,published:true,file:Upload(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"Fixtures","preview.mp4")))));}
        var response=await anonymous.GetAsync($"/media/{id}");Assert.Equal("image/webp",response.Content.Headers.ContentType!.MediaType);string productPage=await customer.GetStringAsync("/products/1");Assert.Contains($"id=\"previewTab{id}\"",productPage);Assert.DoesNotContain("previewTab@",productPage);Assert.Equal("nosniff",response.Headers.GetValues("X-Content-Type-Options").Single());
        int video;await using(var db=database.Open())video=await db.Set<ProductMedia>().MaxAsync(x=>x.Id);using var ranged=new HttpRequestMessage(HttpMethod.Get,$"/media/{video}");ranged.Headers.Range=new System.Net.Http.Headers.RangeHeaderValue(10,30);var partial=await anonymous.SendAsync(ranged);Assert.Equal(HttpStatusCode.PartialContent,partial.StatusCode);Assert.Equal(21,(await partial.Content.ReadAsByteArrayAsync()).Length);
        Assert.Equal(HttpStatusCode.NotFound,(await anonymous.GetAsync("/media/999999")).StatusCode);Assert.Equal(HttpStatusCode.NotFound,(await anonymous.GetAsync("/media/..%2fprivate.zip")).StatusCode);
        await using var verify=database.Open();Assert.Empty(await verify.DownloadAttempts.ToListAsync());Assert.Empty(await verify.DownloadTickets.ToListAsync());Assert.Equal(0,(await verify.Licenses.SingleAsync()).DownloadCount);
        var product=await verify.Products.SingleAsync(x=>x.Id==1);product.IsArchived=true;await verify.SaveChangesAsync();Assert.Equal(HttpStatusCode.NotFound,(await anonymous.GetAsync($"/media/{id}")).StatusCode);
    }
}
