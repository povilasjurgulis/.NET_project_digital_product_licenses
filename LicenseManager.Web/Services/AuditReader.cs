using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class AuditReader(AppDbContext db)
{
    public async Task<AuditListViewModel> ListAsync(AuditQuery query)
    {
        var rows = db.AuditEntries.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Action.Contains(query.Q) || x.EntityId == query.Q);
        if (!string.IsNullOrWhiteSpace(query.Actor)) rows = rows.Where(x => x.ActorUserId == query.Actor);
        if (!string.IsNullOrWhiteSpace(query.EntityType)) rows = rows.Where(x => x.EntityType == query.EntityType);
        if (query.From.HasValue) rows = rows.Where(x => x.CreatedAtUtc >= query.From.Value);
        if (query.To.HasValue) rows = rows.Where(x => x.CreatedAtUtc < query.To.Value);
        var items = await rows.OrderByDescending(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        return new() { Query = query, Items = items.Take(query.PageSize).ToList(), HasNext = items.Count > query.PageSize };
    }
}
