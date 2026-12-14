using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class ReviewService(AppDbContext db, AuditService audit, TimeProvider clock)
{
    private Task<bool> Buyer(string client,int product) => db.OrderItems.AnyAsync(x=>x.ProductId==product && x.Order.ClientId==client &&
        x.Order.PaymentStatus==OrderPaymentStatus.Paid && x.Order.Origin==OrderOrigin.Purchase);
    public async Task<ProductReviews> PublicAsync(int product,string? client,SearchQuery query)
    {
        var all=db.Set<Review>().AsNoTracking().Where(x=>x.ProductId==product && x.Status==ReviewStatus.Approved && !x.IsDeleted);
        int count=await all.CountAsync();double average=await all.AverageAsync(x=>(double?)x.Rating) ?? 0;
        var rows=all;
        if(!string.IsNullOrWhiteSpace(query.Q))rows=rows.Where(x=>x.Text.Contains(query.Q));
        var items=await rows.OrderByDescending(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        var own=client is null?null:await db.Set<Review>().AsNoTracking().SingleOrDefaultAsync(x=>x.ClientId==client && x.ProductId==product && !x.IsDeleted);
        bool buyer=client is not null && await Buyer(client,product);
        return new(items.Take(query.PageSize).ToList(),own,buyer,count,average,query,items.Count>query.PageSize);
    }
    public async Task CreateAsync(string client,int product,ReviewForm form)
    {
        Validate(form);
        await using var tx=await db.Database.BeginTransactionAsync();
        if(!await Buyer(client,product))throw new BusinessException("Only verified purchasers can review this product.");
        if(await db.Set<Review>().AnyAsync(x=>x.ClientId==client && x.ProductId==product && !x.IsDeleted))throw new BusinessException("You already have a review for this product. Edit it below.");
        db.Add(new Review {ClientId=client,ProductId=product,Rating=form.Rating,Text=form.Text.Trim(),CreatedAtUtc=clock.GetUtcNow().UtcDateTime,UpdatedAtUtc=clock.GetUtcNow().UtcDateTime});
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task<int?> EditAsync(string client,int id,ReviewForm? form)
    {
        if(form is not null)Validate(form);
        await using var tx=await db.Database.BeginTransactionAsync();
        var r=await db.Set<Review>().SingleOrDefaultAsync(x=>x.Id==id && x.ClientId==client && !x.IsDeleted);
        if(r is null)return null;
        if(form is null)r.IsDeleted=true;
        else {r.Rating=form.Rating;r.Text=form.Text.Trim();r.Status=ReviewStatus.Pending;r.ModerationReason=null;r.CustomerActivityVersion++;}
        r.Revision=Guid.NewGuid().ToString("N");r.UpdatedAtUtc=clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync();await tx.CommitAsync();return r.ProductId;
    }
    public async Task<ReviewList> ListAsync(ReviewQuery query,string? admin=null)
    {
        var rows=db.Set<Review>().AsNoTracking().Include(x=>x.Product).Where(x=>!x.IsDeleted);
        if(query.Status.HasValue)rows=rows.Where(x=>x.Status==query.Status);
        if(!string.IsNullOrWhiteSpace(query.Q))rows=rows.Where(x=>x.Text.Contains(query.Q)||x.Product.Name.Contains(query.Q));
        var items=await rows.OrderByDescending(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new(items.Take(query.PageSize).ToList(),query,items.Count>query.PageSize){UnreadIds=admin is null?new():await new AdminActivityService(db,clock).ReviewIdsAsync(admin,items.Select(x=>x.Id).ToArray())};
    }
    public Task<Review?> GetAsync(int id)=>db.Set<Review>().AsNoTracking().Include(x=>x.Product).SingleOrDefaultAsync(x=>x.Id==id && !x.IsDeleted);
    public async Task ModerateAsync(int id,bool approve,ReviewModerationForm form)
    {
        Validate(form);
        await using var tx=await db.Database.BeginTransactionAsync();
        var r=await db.Set<Review>().SingleOrDefaultAsync(x=>x.Id==id && !x.IsDeleted) ?? throw new BusinessException("Review unavailable.");
        if(r.Revision!=form.Revision)throw new BusinessException("This review has changed. Open it again and review the current text before deciding.");
        var status=approve?ReviewStatus.Approved:ReviewStatus.Rejected;
        if(r.Status==status)return;
        string before=r.Status.ToString();r.Status=status;r.ModerationReason=form.Reason.Trim();r.Revision=Guid.NewGuid().ToString("N");r.UpdatedAtUtc=clock.GetUtcNow().UtcDateTime;
        audit.Record(approve?"Review.Approve":"Review.Reject","Review",id.ToString(),form.Reason,before,status.ToString());
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    private static void Validate(object form)
    {
        if(!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(form,new(form),null,true))throw new BusinessException("Enter a rating from 1 to 5 and a review of up to 2,000 characters, or a moderation reason of up to 500 characters.");
    }
}
