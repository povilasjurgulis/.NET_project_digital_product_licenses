using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class ReleaseService(AppDbContext db, IFileStorage storage, AuditService audit, TimeProvider clock, ILogger<ReleaseService> logger)
{
    public async Task<int> UploadAsync(int productId, ReleaseForm form, CancellationToken ct = default)
    {
        if (!await db.Products.AnyAsync(x => x.Id == productId, ct)) throw new BusinessException("Product not found.");
        Validate(form);
        if (form.File is null || form.File.Length == 0) throw new BusinessException("Select a ZIP file.");
        await using var source = form.File.OpenReadStream();
        StoredFile file = await storage.StoreAsync(source, form.File.FileName, ct);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var release = new ProductRelease { ProductId=productId, VersionLabel=form.VersionLabel.Trim(), Changelog=form.Changelog?.Trim() ?? "",
                StorageKey=file.Key, OriginalFileName=file.Name, SizeBytes=file.SizeBytes, Sha256=file.Sha256, CreatedAtUtc=clock.GetUtcNow().UtcDateTime };
            db.ProductReleases.Add(release);
            await db.SaveChangesAsync(ct);
            audit.Record("Release.Uploaded", "ProductRelease", release.Id.ToString(), "Draft ZIP uploaded", "", Summary(release));
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return release.Id;
        }
        catch
        {
            try { storage.Delete(file.Key); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { logger.LogError("Nepavyko pašalinti nepavykusio įkėlimo failo. Reikalinga saugyklos peržiūra."); }
            throw;
        }
    }

    public async Task ChangeAsync(int id, string action, ReleaseForm? form = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var r = await db.ProductReleases.FindAsync(id) ?? throw new BusinessException("Release not found.");
        string before = Summary(r);
        if (action == "Edit")
        {
            if (r.Status != ReleaseStatus.Draft) throw new BusinessException("Only drafts can be edited. Upload a new release to change the ZIP.");
            Validate(form!); r.VersionLabel=form!.VersionLabel.Trim(); r.Changelog=form.Changelog?.Trim() ?? "";
        }
        else if (action == "Publish")
        {
            if (r.Status != ReleaseStatus.Draft) throw new BusinessException("Only drafts can be published.");
            if (!await storage.VerifyAsync(r.StorageKey, r.SizeBytes, r.Sha256)) throw new BusinessException("The file is missing or its integrity check failed.");
            r.Status=ReleaseStatus.Published; r.PublishedAtUtc=clock.GetUtcNow().UtcDateTime;
            await new NotificationService(db,clock).PublishedAsync(r);
        }
        else if (action == "Archive") r.Status=ReleaseStatus.Archived;
        else throw new BusinessException("Unknown release action.");
        audit.Record("Release."+action, "ProductRelease", id.ToString(), "Release updated", before, Summary(r));
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public Task<ProductRelease?> GetAsync(int id) => db.ProductReleases.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
    public async Task<ReleaseListViewModel> ListAsync(int productId, ReleaseQuery query)
    {
        var rows = db.ProductReleases.AsNoTracking().Where(x => x.ProductId == productId);
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.VersionLabel.Contains(query.Q) || x.Changelog.Contains(query.Q));
        if (query.Status.HasValue) rows = rows.Where(x => x.Status == query.Status.Value);
        var items = await rows.OrderByDescending(x => x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new() { ProductId=productId, Query=query, Items=items.Take(query.PageSize).ToList(), HasNext=items.Count>query.PageSize };
    }
    public async Task<PublicReleaseListViewModel> PublicAsync(int productId, SearchQuery query)
    {
        var rows=db.ProductReleases.AsNoTracking().Where(x=>x.ProductId==productId && x.Status==ReleaseStatus.Published);
        if (!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>x.VersionLabel.Contains(query.Q) || x.Changelog.Contains(query.Q));
        var items=await rows.OrderByDescending(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1)
            .Select(x=>new PublicRelease(x.Id,x.VersionLabel,x.Changelog,x.PublishedAtUtc,x.SizeBytes,x.Sha256)).ToListAsync();
        return new() { ProductId=productId, Query=query, Items=items.Take(query.PageSize).ToList(),HasNext=items.Count>query.PageSize };
    }
    private static void Validate(ReleaseForm form)
    {
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(form,new(form),null,true))
            throw new BusinessException("Use up to 60 letters, numbers, dots, underscores or hyphens for the version. Release notes allow up to 4,000 characters.");
    }
    private static string Summary(ProductRelease r) => $"Product={r.ProductId}; Version={r.VersionLabel}; Status={r.Status}; Bytes={r.SizeBytes}; SHA256={r.Sha256}; Changelog={r.Changelog}";
}
