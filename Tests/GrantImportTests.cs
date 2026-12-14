using System.Text;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class GrantImportTests
{
    private static readonly LicenseManagementTests.FixedClock Clock=new(new DateTimeOffset(2030,1,1,0,0,0,TimeSpan.Zero));
    private static GrantImportService Service(AppDbContext db)=>new(db,LicenseManagementTests.Admin(db,Clock),AuditTests.Audit(db),Clock,RenewalTests.Protection);
    internal static GrantImportUpload Upload(string rows,string reason="CSV test")
    {
        var bytes=Encoding.UTF8.GetBytes("customer_email,product_id,download_limit,validity_days\r\n"+rows);
        return new(){Reason=reason,File=new FormFile(new MemoryStream(bytes),0,bytes.Length,"File","grants.csv")};
    }
    [Fact]
    public async Task Admin_upload_preview_confirm_and_batch_pages_work_with_real_csrf()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var factory=new PurchaseWebFactory(database);
        using var owner=await factory.SignedIn("client-a");using var admin=await factory.SignedIn("client-b",true);
        Assert.Equal(System.Net.HttpStatusCode.Redirect,(await owner.GetAsync("/admin/license-imports")).StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest,(await admin.PostAsync("/admin/license-imports/preview",new FormUrlEncodedContent([]))).StatusCode);
        string upload=await admin.GetStringAsync("/admin/license-imports/upload");
        var token=System.Text.RegularExpressions.Regex.Match(upload,"name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        using var content=new System.Net.Http.MultipartFormDataContent();content.Add(new System.Net.Http.StringContent(System.Net.WebUtility.HtmlDecode(token)),"__RequestVerificationToken");content.Add(new System.Net.Http.StringContent("HTTP import"),"Reason");
        content.Add(new System.Net.Http.ByteArrayContent(Encoding.UTF8.GetBytes("customer_email,product_id,download_limit,validity_days\nclient-a@example.test,1,7,0")),"File","grant.csv");
        var preview=await admin.PostAsync("/admin/license-imports/preview",content);Assert.Equal(System.Net.HttpStatusCode.Redirect,preview.StatusCode);
        string detail=await admin.GetStringAsync(preview.Headers.Location!);Assert.Contains("Shake Presets",detail);
        string confirmation=System.Text.RegularExpressions.Regex.Match(detail,"name=\"confirmationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        await Post(admin,preview.Headers.Location!.OriginalString+"/confirm",detail,("confirmationToken",System.Net.WebUtility.HtmlDecode(confirmation)));
        string completed=await admin.GetStringAsync(preview.Headers.Location!);Assert.Contains("Completed",completed);Assert.Contains("Granted",completed);
    }
    [Fact]
    public void Parser_handles_quoted_fields_embedded_newlines_row_numbers_duplicates_and_bounds()
    {
        var rows=GrantImportService.Parse("customer_email,product_id,download_limit,validity_days\n\"client-a@example.test\",1,5,0\nclient-a@example.test,1,,\n\"not,an\nemail\",2,,");
        Assert.Null(rows[0].Error);Assert.Equal(2,rows[0].RowNumber);Assert.Equal(0,rows[0].ValidityOverride);Assert.Contains("Duplicate",rows[1].Error);Assert.NotNull(rows[2].Error);
        Assert.Throws<BusinessException>(()=>GrantImportService.Parse("bad,header\n1,2"));
        Assert.Throws<BusinessException>(()=>GrantImportService.Parse("customer_email,product_id,download_limit,validity_days\n\"unterminated"));
        Assert.Throws<BusinessException>(()=>GrantImportService.Parse("customer_email,product_id,download_limit,validity_days\n"+string.Join('\n',Enumerable.Repeat("a@example.test,1,,",101))));
        Assert.NotNull(GrantImportService.Parse("customer_email,product_id,download_limit,validity_days\na@example.test,1,-1,9999")[0].Error);
    }
    [Fact]
    public async Task Validated_preview_is_owner_bound_tamper_protected_idempotent_and_preserves_grant_rules()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var service=Service(db);
        string id=await service.PreviewAsync("client-b",Upload("client-a@example.test,1,8,0\nclient-a@example.test,2,,10"));
        Assert.Empty(await db.Licenses.ToListAsync());var preview=await service.DetailsAsync("client-b",id,1);Assert.Equal(0,preview!.Batch.ErrorCount);Assert.Equal("Shake Presets",preview.Rows[0].ProductName);
        Assert.Null(await service.DetailsAsync("client-a",id,1));await Assert.ThrowsAsync<BusinessException>(()=>service.ConfirmAsync("client-a",id,preview.ConfirmationToken,false));
        await Assert.ThrowsAsync<BusinessException>(()=>service.ConfirmAsync("client-b",id,preview.ConfirmationToken+"broken",false));
        await service.ConfirmAsync("client-b",id,preview.ConfirmationToken,false);await service.ConfirmAsync("client-b",id,preview.ConfirmationToken,false);
        db.ChangeTracker.Clear();var licenses=await db.Licenses.OrderBy(x=>x.LicenseId).ToListAsync();Assert.Equal(2,licenses.Count);Assert.Equal(8,licenses[0].DownloadLimit);Assert.Null(licenses[0].ExpiresAtUtc);Assert.Equal(Clock.Now.UtcDateTime.AddDays(10),licenses[1].ExpiresAtUtc);
        Assert.All(await db.Orders.ToListAsync(),o=>Assert.Equal(OrderOrigin.AdminGrant,o.Origin));Assert.Equal(2,await db.AuditEntries.CountAsync(x=>x.Action=="License.Granted"));Assert.Equal(GrantImportStatus.Completed,(await service.DetailsAsync("client-b",id,1))!.Batch.Status);
        string again=await service.PreviewAsync("client-b",Upload("client-a@example.test,1,,"));var duplicate=await service.DetailsAsync("client-b",again,1);Assert.True(duplicate!.Rows[0].ExistingOwnership);
        await Assert.ThrowsAsync<BusinessException>(()=>service.ConfirmAsync("client-b",again,duplicate.ConfirmationToken,false));await service.ConfirmAsync("client-b",again,duplicate.ConfirmationToken,true);Assert.Equal(3,await db.Licenses.CountAsync());
    }
    [Fact]
    public async Task Invalid_changed_or_expired_previews_never_grant_partial_rows_and_audit_failure_rolls_back()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var service=Service(db);
        string invalid=await service.PreviewAsync("client-b",Upload("client-a@example.test,1,,\nmissing@example.test,2,,"));var p=await service.DetailsAsync("client-b",invalid,1);Assert.Equal(1,p!.Batch.ErrorCount);await Assert.ThrowsAsync<BusinessException>(()=>service.ConfirmAsync("client-b",invalid,p.ConfirmationToken,false));Assert.Empty(await db.Licenses.ToListAsync());
        string id=await service.PreviewAsync("client-b",Upload("client-a@example.test,1,,\nclient-a@example.test,2,,"));p=await service.DetailsAsync("client-b",id,1);
        var product=await db.Products.SingleAsync(x=>x.Id==2);product.Name="Changed terms";await db.SaveChangesAsync();await Assert.ThrowsAsync<BusinessException>(()=>service.ConfirmAsync("client-b",id,p!.ConfirmationToken,false));Assert.Empty(await db.Orders.ToListAsync());
        id=await service.PreviewAsync("client-b",Upload("client-a@example.test,1,,\nclient-a@example.test,2,,"));p=await service.DetailsAsync("client-b",id,1);
        await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailImportedAudit BEFORE INSERT ON AuditEntries WHEN NEW.Action='License.Granted' BEGIN SELECT RAISE(ABORT,'test failure'); END;");
        await Assert.ThrowsAsync<DbUpdateException>(()=>service.ConfirmAsync("client-b",id,p!.ConfirmationToken,false));db.ChangeTracker.Clear();Assert.Empty(await db.Licenses.ToListAsync());Assert.Empty(await db.Orders.ToListAsync());Assert.Equal(GrantImportStatus.Preview,(await service.DetailsAsync("client-b",id,1))!.Batch.Status);
        await db.Database.ExecuteSqlRawAsync("DROP TRIGGER FailImportedAudit;");
        await db.Set<GrantImportBatch>().Where(x=>x.Id==id).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.ExpiresAtUtc,Clock.Now.UtcDateTime.AddMinutes(-1)));
        p=await service.DetailsAsync("client-b",id,1);await Assert.ThrowsAsync<BusinessException>(()=>service.ConfirmAsync("client-b",id,p!.ConfirmationToken,false));
    }
    [Fact]
    public async Task Concurrent_confirmation_creates_exactly_one_batch_and_checks_blocked_accounts()
    {
        await using var database=await PurchaseDatabase.CreateAsync();string id,token;
        await using(var db=database.Open()){var service=Service(db);id=await service.PreviewAsync("client-b",Upload("client-a@example.test,1,,"));token=(await service.DetailsAsync("client-b",id,1))!.ConfirmationToken;}
        await using(var a=database.Open())await using(var b=database.Open())await Task.WhenAll(Task.Run(()=>Service(a).ConfirmAsync("client-b",id,token,false)),Task.Run(()=>Service(b).ConfirmAsync("client-b",id,token,false)));
        await using var verify=database.Open();Assert.Single(await verify.Licenses.ToListAsync());
        string blocked=await Service(verify).PreviewAsync("client-b",Upload("client-a@example.test,2,,"));var preview=await Service(verify).DetailsAsync("client-b",blocked,1);
        var user=await verify.Users.SingleAsync(x=>x.Id=="client-a");user.LockoutEnd=Clock.Now.AddDays(1);await verify.SaveChangesAsync();await Assert.ThrowsAsync<BusinessException>(()=>Service(verify).ConfirmAsync("client-b",blocked,preview!.ConfirmationToken,false));Assert.Single(await verify.Licenses.ToListAsync());
        var tooLarge=Upload("client-a@example.test,1,,");tooLarge.File=new FormFile(new MemoryStream(new byte[1048577]),0,1048577,"File","large.csv");await Assert.ThrowsAsync<BusinessException>(()=>Service(verify).PreviewAsync("client-b",tooLarge));
    }
}
