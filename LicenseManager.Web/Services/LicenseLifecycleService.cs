using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
namespace LicenseManager.Web.Services;

public class LifecycleQuery : SearchQuery
{
    [RegularExpression("^(expiring7|expiring30|expired|exhausted|all)$")] public string Status { get; set; } = "expiring7";
    [StringLength(100)] public string? ClientId { get; set; }
    [Range(1,int.MaxValue)] public int? ProductId { get; set; }
    [DataType(DataType.Date)] public DateTime? From { get; set; }
    [DataType(DataType.Date)] public DateTime? To { get; set; }
}
public record LifecycleRow(License License, string Customer);
public record LifecyclePage(List<LifecycleRow> Items, LifecycleQuery Query, bool HasNext, List<NamedChoice> Products, List<NamedChoice> Customers, ReminderRun? LastRun);
public class LicenseLifecycleService(AppDbContext db, TimeProvider clock, ExpiryReminderService reminders)
{
    public async Task<LifecyclePage> ListAsync(LifecycleQuery query)
    {
        UtcDateRange.Validate(query.From, query.To);
        DateTime now = clock.GetUtcNow().UtcDateTime;
        var rows = db.Licenses.AsNoTracking().Include(x => x.OrderItem.Product).Include(x => x.OrderItem.Order)
            .Where(x => x.OrderItem.Order.PaymentStatus == OrderPaymentStatus.Paid);
        rows = query.Status switch {
            "expiring7" => rows.Where(x => x.IsActive && x.ExpiresAtUtc > now && x.ExpiresAtUtc <= now.AddDays(7)),
            "expiring30" => rows.Where(x => x.IsActive && x.ExpiresAtUtc > now && x.ExpiresAtUtc <= now.AddDays(30)),
            "expired" => rows.Where(x => x.ExpiresAtUtc <= now),
            "exhausted" => rows.Where(x => x.DownloadCount >= x.DownloadLimit), _ => rows
        };
        if (!string.IsNullOrWhiteSpace(query.ClientId)) rows = rows.Where(x => x.OrderItem.Order.ClientId == query.ClientId);
        if (query.ProductId.HasValue) rows = rows.Where(x => x.ProductId == query.ProductId);
        if (query.From.HasValue) rows = rows.Where(x => x.ExpiresAtUtc >= query.From.Value);
        if (query.To.HasValue) rows = rows.Where(x => x.ExpiresAtUtc < query.To.Value);
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.OrderItem.Product.Name.Contains(query.Q) || db.Users.Any(u => u.Id == x.OrderItem.Order.ClientId && u.Email!.Contains(query.Q)));
        var items = await rows.OrderBy(x => x.ExpiresAtUtc).ThenBy(x => x.LicenseId).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        string[] owners = items.Select(x => x.OrderItem.Order.ClientId).Distinct().ToArray();
        var names = await db.Users.Where(x => owners.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Email ?? "Customer");
        var choices = new NamedChoicesService(db);
        return new(items.Take(query.PageSize).Select(x => new LifecycleRow(x, names[x.OrderItem.Order.ClientId])).ToList(), query, items.Count > query.PageSize,
            await choices.ProductsAsync(query.ProductId), await choices.CustomersAsync(query.ClientId), await reminders.LastRunAsync());
    }
}
