using System.Net;
using LicenseManager.Web.Services;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;

public class ReviewTests
{
    private static ReviewService Service(AppDbContext db)=>new(db,AuditTests.Audit(db),TimeProvider.System);
    private static async Task Buy(AppDbContext db,string client)
    {var service=new PurchaseService(db);int order=(await service.CreateOrderAsync(client,1))!.Value;await service.PayAsync(client,order);}

    [Fact]
    public async Task Reviews_require_paid_purchase_not_admin_grant_and_unique_active_review_is_enforced()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var service=Service(db);
        await Assert.ThrowsAsync<BusinessException>(()=>service.CreateAsync("client-a",1,new(){Rating=5,Text="No purchase"}));
        await LicenseManagementTests.Admin(db).GrantAsync(new(){ClientEmail="client-a@example.test",ProductId=1,Reason="Grant"});
        await Assert.ThrowsAsync<BusinessException>(()=>service.CreateAsync("client-a",1,new(){Rating=5,Text="Grant only"}));
        await Buy(db,"client-a");await service.CreateAsync("client-a",1,new(){Rating=5,Text="Bought it"});
        await Assert.ThrowsAsync<BusinessException>(()=>service.CreateAsync("client-a",1,new(){Rating=3,Text="Duplicate"}));
        db.Add(new Review{ClientId="client-a",ProductId=1,Rating=3,Text="DB duplicate"});await Assert.ThrowsAsync<DbUpdateException>(()=>db.SaveChangesAsync());
        await using var verify=database.Open();Assert.Single(await verify.Set<Review>().ToListAsync());
    }
    [Fact]
    public async Task Only_approved_undeleted_reviews_count_and_edit_returns_to_moderation()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var service=Service(db);
        foreach(string client in new[]{"client-a","client-b"}){await Buy(db,client);await service.CreateAsync(client,1,new(){Rating=client=="client-a"?2:4,Text="Review"});}
        Assert.Equal(0,(await service.PublicAsync(1,null,new())).Count);
        var reviews=await db.Set<Review>().OrderBy(x=>x.Id).ToListAsync();
        foreach(var r in reviews)await service.ModerateAsync(r.Id,true,new(){Reason="Verified"});
        var summary=await service.PublicAsync(1,null,new());Assert.Equal(2,summary.Count);Assert.Equal(3d,summary.Average);
        Assert.Null(await service.EditAsync("client-b",reviews[0].Id,new(){Rating=1,Text="Foreign"}));
        await service.EditAsync("client-a",reviews[0].Id,new(){Rating=5,Text="Edited"});
        summary=await service.PublicAsync(1,null,new());Assert.Single(summary.Items);Assert.Equal(4d,summary.Average);
        await service.ModerateAsync(reviews[0].Id,false,new(){Reason="Needs revision"});
        Assert.Equal(ReviewStatus.Rejected,(await service.PublicAsync(1,"client-a",new())).Own!.Status);
        await service.EditAsync("client-b",reviews[1].Id,null);Assert.Equal(0,(await service.PublicAsync(1,null,new())).Count);
        await service.CreateAsync("client-b",1,new(){Rating=3,Text="Replacement"});
        Assert.False(db.Database.HasPendingModelChanges());
    }
    [Fact]
    public async Task Review_http_moderation_owner_validation_encoding_and_csrf_work()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using(var db=database.Open())await Buy(db,"client-a");
        await using var factory=new PurchaseWebFactory(database);using var a=await factory.SignedIn("client-a");using var admin=await factory.SignedIn("client-b",true);
        string page=await a.GetStringAsync("/products/1");
        Assert.Equal(HttpStatusCode.BadRequest,(await Post(a,"/products/1/reviews",page,("Rating","9"),("Text","Bad"))).StatusCode);
        await Post(a,"/products/1/reviews",page,("Rating","5"),("Text","<b>Great</b>"));
        await Post(a,"/products/1/reviews",page,("Rating","5"),("Text","Repeat"));
        int id;await using(var db=database.Open())id=(await db.Set<Review>().SingleAsync()).Id;
        string queue=await admin.GetStringAsync("/admin/reviews");Assert.Contains("&lt;b&gt;Great&lt;/b&gt;",queue);
        Assert.Equal(HttpStatusCode.NotFound,(await Post(admin,$"/reviews/{id}/delete",queue)).StatusCode);
        await Post(admin,$"/admin/reviews/{id}/approve",queue,("Reason","Approved"));
        using var anonymous=factory.Anonymous();string publicPage=await anonymous.GetStringAsync("/products/1");Assert.Contains("5.0 / 5",publicPage);
        Assert.Contains("&lt;b&gt;Great&lt;/b&gt;",publicPage);
        Assert.Equal(HttpStatusCode.BadRequest,(await a.PostAsync($"/reviews/{id}/delete",new FormUrlEncodedContent(new Dictionary<string,string>()))).StatusCode);
        await Post(a,$"/reviews/{id}/edit",page,("Rating","4"),("Text","New text"));
        Assert.Contains("No approved reviews yet.",await anonymous.GetStringAsync("/products/1"));
    }
}
