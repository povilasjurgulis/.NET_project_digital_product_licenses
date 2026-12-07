using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class NotificationQuery : SearchQuery { public bool? Unread { get; set; } }
public record NotificationList(List<Notification> Items, NotificationQuery Query, bool HasNext);

public class NotificationService(AppDbContext db, TimeProvider clock)
{
    // Adds only. The business operation controls SaveChanges and the transaction.
    public async Task QueueAsync(string client, string key, string title, string body, string url)
    {
        if (!url.StartsWith('/') || url.StartsWith("//") || url.Contains('\\') || url.Any(char.IsControl)) throw new InvalidOperationException("Use a local notification link.");
        if (db.Set<Notification>().Local.Any(x=>x.ClientId==client && x.EventKey==key) || await db.Set<Notification>().AnyAsync(x=>x.ClientId==client && x.EventKey==key)) return;
        db.Add(new Notification { ClientId=client,EventKey=key,Title=title,Body=body,Url=url,CreatedAtUtc=clock.GetUtcNow().UtcDateTime });
    }
    public async Task PublishedAsync(ProductRelease release)
    {
        if(db.Database.CurrentTransaction is null) throw new InvalidOperationException("Publication requires a transaction.");
        // One database statement handles all distinct owners without loading the entire audience.
        string key=$"release:{release.Id}", body=$"Version {release.VersionLabel} is available in My Library.";
        DateTime now=clock.GetUtcNow().UtcDateTime;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT OR IGNORE INTO Notifications (ClientId, EventKey, Title, Body, Url, CreatedAtUtc)
            SELECT DISTINCT o.ClientId, {key}, 'New release available', {body}, '/Licenses', {now}
            FROM Licenses l JOIN OrderItems i ON i.OrderItemId=l.OrderItemId JOIN Orders o ON o.OrderId=i.OrderId
            WHERE l.ProductId={release.ProductId} AND o.PaymentStatus={(int)OrderPaymentStatus.Paid};
            """);
    }
    public Task<int> UnreadCountAsync(string client)=>db.Set<Notification>().CountAsync(x=>x.ClientId==client && x.ReadAtUtc==null);
    public async Task<NotificationList> ListAsync(string client,NotificationQuery query)
    {
        var rows=db.Set<Notification>().AsNoTracking().Where(x=>x.ClientId==client);
        if(query.Unread.HasValue) rows=rows.Where(x=>(x.ReadAtUtc==null)==query.Unread);
        if(!string.IsNullOrWhiteSpace(query.Q))rows=rows.Where(x=>x.Title.Contains(query.Q)||x.Body.Contains(query.Q));
        var items=await rows.OrderByDescending(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new(items.Take(query.PageSize).ToList(),query,items.Count>query.PageSize);
    }
    public async Task<bool> ReadAsync(string client,long id)
    {
        if(!await db.Set<Notification>().AnyAsync(x=>x.ClientId==client && x.Id==id))return false;
        await db.Set<Notification>().Where(x=>x.ClientId==client && x.Id==id && x.ReadAtUtc==null).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.ReadAtUtc,(DateTime?)clock.GetUtcNow().UtcDateTime));
        return true;
    }
    public Task ReadAllAsync(string client)=>db.Set<Notification>().Where(x=>x.ClientId==client && x.ReadAtUtc==null)
        .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.ReadAtUtc,(DateTime?)clock.GetUtcNow().UtcDateTime));
}
