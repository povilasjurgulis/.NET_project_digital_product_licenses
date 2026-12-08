using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class LicensePlanService(AppDbContext db, AuditService audit)
{
    public async Task<PlanListViewModel> ListAsync(SearchQuery query)
    {
        var rows=db.LicensePlans.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>x.Name.Contains(query.Q));
        var items=await rows.OrderBy(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new() { Query=query, Items=items.Take(query.PageSize).ToList(), HasNext=items.Count>query.PageSize };
    }
    public async Task SaveAsync(int? id, LicensePlanForm? form, bool archive=false)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        var p=id.HasValue ? await db.LicensePlans.FindAsync(id.Value) : new LicensePlan();
        if(p is null) throw new BusinessException("Plan not found.");
        string before=Summary(p);
        if(archive) p.IsArchived=true;
        else
        {
            if(form?.UseExpiryChoice==true)
            {
                if(form.NoExpiry)form.ValidityDays=null;
                else if(!form.ValidityDays.HasValue)throw new BusinessException("Enter a validity period or choose No expiry.");
            }
            if(form is null || !System.ComponentModel.DataAnnotations.Validator.TryValidateObject(form,new(form),null,true))
                throw new BusinessException("Check the plan name, limit and duration.");
            string normalized=form.Name.Trim().ToUpperInvariant();
            if(await db.LicensePlans.AnyAsync(x=>x.NormalizedName==normalized && x.Id!=(id??0))) throw new BusinessException("A plan with this name already exists.");
            p.Name=form.Name.Trim();p.NormalizedName=normalized;p.DownloadLimit=form.DownloadLimit;p.ValidityDays=form.ValidityDays;
        }
        if(!id.HasValue) db.LicensePlans.Add(p);
        await db.SaveChangesAsync();
        audit.Record(archive?"Plan.Archived":id.HasValue?"Plan.Updated":"Plan.Created","LicensePlan",p.Id.ToString(),"License plan updated",before,Summary(p));
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    private static string Summary(LicensePlan p)=>$"Name={p.Name}; Limit={p.DownloadLimit}; Days={p.ValidityDays}; Archived={p.IsArchived}";
}
