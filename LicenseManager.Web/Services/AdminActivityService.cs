using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public record AdminUnreadCounts(int Support,int Reviews);
public class AdminActivityService(AppDbContext db,TimeProvider clock)
{
    private IQueryable<SupportTicket> UnseenSupport(string admin)=>db.Set<SupportTicket>().AsNoTracking().Where(t=>t.CustomerActivityVersion>0 &&
        !db.Set<AdminSeenItem>().Any(s=>s.AdminId==admin && s.Kind=="Support" && s.EntityId==t.Id && s.Version>=t.CustomerActivityVersion));
    private IQueryable<Review> UnseenReviews(string admin)=>db.Set<Review>().AsNoTracking().Where(r=>!r.IsDeleted && r.Status==ReviewStatus.Pending &&
        !db.Set<AdminSeenItem>().Any(s=>s.AdminId==admin && s.Kind=="Reviews" && s.EntityId==r.Id && s.Version>=r.CustomerActivityVersion));
    public async Task<AdminUnreadCounts> CountsAsync(string admin)=>new(await UnseenSupport(admin).CountAsync(),await UnseenReviews(admin).CountAsync());
    public async Task<HashSet<int>> SupportIdsAsync(string admin,int[] ids)=>(await UnseenSupport(admin).Where(x=>ids.Contains(x.Id)).Select(x=>x.Id).ToListAsync()).ToHashSet();
    public async Task<HashSet<int>> ReviewIdsAsync(string admin,int[] ids)=>(await UnseenReviews(admin).Where(x=>ids.Contains(x.Id)).Select(x=>x.Id).ToListAsync()).ToHashSet();
    public async Task<bool> AcknowledgeAsync(string admin,string kind,int id,long version)
    {
        long? current=kind switch {
            "Support"=>await db.Set<SupportTicket>().Where(x=>x.Id==id).Select(x=>(long?)x.CustomerActivityVersion).SingleOrDefaultAsync(),
            "Reviews"=>await db.Set<Review>().Where(x=>x.Id==id && !x.IsDeleted).Select(x=>(long?)x.CustomerActivityVersion).SingleOrDefaultAsync(),_=>null};
        if(current is null || version<=0 || version>current)return false;
        DateTime now=clock.GetUtcNow().UtcDateTime;
        // Acknowledge exactly what was rendered, never a later reply. Repeated/out-of-order POSTs are harmless.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO AdminSeenItem (AdminId,Kind,EntityId,Version,SeenAtUtc) VALUES ({admin},{kind},{id},{version},{now})
            ON CONFLICT(AdminId,Kind,EntityId) DO UPDATE SET Version=MAX(Version,excluded.Version),SeenAtUtc=excluded.SeenAtUtc;
            """);
        return true;
    }
}
