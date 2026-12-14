using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
namespace LicenseManager.Web.Services;
public class MediaForm
{
    [Required] public string Revision {get;set;}="";
    public int? Id {get;set;}
    public bool Cover {get;set;}
    [Required,StringLength(100)] public string Title {get;set;}="";
    [StringLength(500)] public string? Caption {get;set;}
    [StringLength(300)] public string? AltText {get;set;}
    public bool Published {get;set;}
    public IFormFile? File {get;set;}
    [ValidateNever] public Product Product {get;set;}=null!;
    [ValidateNever] public List<ProductMedia> Items {get;set;}=[];
}
public class ProductMediaService(AppDbContext db,PublicMediaStorage storage,AuditService audit,ILogger<ProductMediaService> logger)
{
    public async Task<bool> FillAsync(int productId,MediaForm form)
    {
        var product=await db.Products.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==productId);if(product is null)return false;
        form.Product=product;form.Items=await db.Set<ProductMedia>().AsNoTracking().Where(x=>x.ProductId==productId).OrderByDescending(x=>x.IsCover).ThenBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).ToListAsync();return true;
    }
    public Task<List<ProductMedia>> PublicAsync(int productId)=>db.Set<ProductMedia>().AsNoTracking().Where(x=>x.ProductId==productId && !x.IsCover && x.IsPublished && !x.Product.IsArchived && !x.Product.Category.IsArchived && !x.Product.DefaultLicensePlan.IsArchived).OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).Take(10).ToListAsync();
    public Task<ProductMedia?> FindAsync(int id,bool admin)=>db.Set<ProductMedia>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && (admin || x.IsPublished && !x.Product.IsArchived && !x.Product.Category.IsArchived && !x.Product.DefaultLicensePlan.IsArchived));
    private async Task<Product> CurrentAsync(int productId,string revision){var p=await db.Products.SingleOrDefaultAsync(x=>x.Id==productId)??throw new BusinessException("Product not found.");if(p.MediaRevision!=revision)throw new BusinessException("Product media changed. Refresh and review it again.");p.MediaRevision=Guid.NewGuid().ToString("N");return p;}
    public async Task SaveAsync(int productId,MediaForm form,CancellationToken ct=default)
    {
        var errors=new List<ValidationResult>();if(!Validator.TryValidateObject(form,new(form),errors,true))throw new BusinessException("Check the media title and metadata lengths.");
        if(form.Id is null && form.File is null)throw new BusinessException("Choose a media file.");
        UploadedMedia? uploaded=null;var obsolete=new List<string>();bool committed=false;
        try{
            if(form.File is not null)uploaded=await storage.StoreAsync(form.File,form.Cover,ct);
            await using var tx=await db.Database.BeginTransactionAsync(ct);
            var product=await CurrentAsync(productId,form.Revision);
            var items=await db.Set<ProductMedia>().Where(x=>x.ProductId==productId).ToListAsync(ct);
            var row=form.Id.HasValue?items.SingleOrDefault(x=>x.Id==form.Id && x.IsCover==form.Cover)??throw new BusinessException("Media not found."):new ProductMedia{ProductId=productId,IsCover=form.Cover,DisplayOrder=items.Count};
            if(form.Id is null && !form.Cover && items.Count(x=>!x.IsCover)>=10)throw new BusinessException("A product can have up to 10 gallery items.");
            if(uploaded is not null){obsolete.Add(row.StorageKey);obsolete.Add(row.PosterKey);row.StorageKey=uploaded.Key;row.PosterKey=uploaded.Poster;row.ContentType=uploaded.ContentType;row.Length=uploaded.Length;row.Width=uploaded.Width;row.Height=uploaded.Height;}
            if(row.ContentType.StartsWith("image/") && string.IsNullOrWhiteSpace(form.AltText))throw new BusinessException("Describe the image in the alternative text field.");
            row.Title=form.Title.Trim();row.Caption=form.Caption?.Trim()??"";row.AltText=form.AltText?.Trim()??"";row.IsPublished=form.Published;
            if(form.Cover){foreach(var old in items.Where(x=>x.IsCover && x.Id!=row.Id && x.IsPublished==row.IsPublished)){db.Remove(old);obsolete.Add(old.StorageKey);obsolete.Add(old.PosterKey);}}
            if(form.Id is null)db.Add(row);await db.SaveChangesAsync(ct);
            if(row.IsCover && row.IsPublished)product.CoverPath=$"/media/{row.Id}";
            else if(row.IsCover && product.CoverPath==$"/media/{row.Id}")product.CoverPath="/images/product-cover.svg";
            audit.Record("Product.MediaSaved","Product",productId.ToString(),"Promotional media updated","",$"Media={row.Id}; Cover={row.IsCover}; Published={row.IsPublished}; Title={row.Title}");
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);committed=true;
        }finally{
            if(!committed && uploaded is not null){storage.Delete(uploaded.Key);storage.Delete(uploaded.Poster);}
        }
        await CleanupAsync(obsolete);
    }
    public async Task RemoveAsync(int productId,int id,string revision)
    {
        await using var tx=await db.Database.BeginTransactionAsync();var product=await CurrentAsync(productId,revision);
        var row=await db.Set<ProductMedia>().SingleOrDefaultAsync(x=>x.Id==id && x.ProductId==productId)??throw new BusinessException("Media not found.");
        db.Remove(row);if(product.CoverPath==$"/media/{id}")product.CoverPath="/images/product-cover.svg";
        audit.Record("Product.MediaRemoved","Product",productId.ToString(),"Promotional media removed",$"Media={id}","");await db.SaveChangesAsync();await tx.CommitAsync();await CleanupAsync([row.StorageKey,row.PosterKey]);
    }
    public async Task DefaultCoverAsync(int productId,string revision)
    {
        await using var tx=await db.Database.BeginTransactionAsync();var product=await CurrentAsync(productId,revision);
        if(await db.Set<ProductMedia>().AnyAsync(x=>x.ProductId==productId && x.IsCover && x.IsPublished))throw new BusinessException("Remove the published cover item to restore the default.");
        string before=product.CoverPath;product.CoverPath="/images/product-cover.svg";
        audit.Record("Product.CoverRemoved","Product",productId.ToString(),"Default cover restored",before,product.CoverPath);await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task MoveAsync(int productId,int id,string revision,bool up)
    {
        await using var tx=await db.Database.BeginTransactionAsync();await CurrentAsync(productId,revision);
        var rows=await db.Set<ProductMedia>().Where(x=>x.ProductId==productId && !x.IsCover).OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).ToListAsync();int index=rows.FindIndex(x=>x.Id==id),target=index+(up?-1:1);
        if(index<0)throw new BusinessException("Media not found.");
        if(target>=0 && target<rows.Count){(rows[index],rows[target])=(rows[target],rows[index]);for(int i=0;i<rows.Count;i++)rows[i].DisplayOrder=i;}
        audit.Record("Product.MediaReordered","Product",productId.ToString(),"Preview order changed","",string.Join(',',rows.Select(x=>x.Id)));await db.SaveChangesAsync();await tx.CommitAsync();
    }
    private async Task CleanupAsync(IEnumerable<string> keys)
    {
        foreach(string key in keys.Where(x=>!string.IsNullOrEmpty(x)).Distinct()){
            if(await db.Set<ProductMedia>().AnyAsync(x=>x.StorageKey==key||x.PosterKey==key))continue;
            try{storage.Delete(key);}catch(IOException){logger.LogWarning("An unreferenced promotional media file could not be removed.");}
        }
    }
}
