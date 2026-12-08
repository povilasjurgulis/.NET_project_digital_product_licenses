using System.Security.Claims;

namespace LicenseManager.Web.Services;

// Tik įtraukia į tą patį DbContext. SaveChanges / transakciją valdo verslo operacija.
public class AuditService(AppDbContext db, IHttpContextAccessor http, TimeProvider clock)
{
    public void Record(string action, string type, string id, string reason, string before, string after,
        string? systemActor = null)
    {
        string actor = systemActor ?? http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("An audit actor is required.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            throw new BusinessException("Enter a reason (up to 500 characters).");
        db.AuditEntries.Add(new AuditEntry(actor, action, type, id, reason.Trim(), before, after,
            http.HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N"), clock.GetUtcNow().UtcDateTime));
    }
}

public class BusinessException(string message) : Exception(message)
{
    public string? Field {get;init;}
}
