using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LicenseManager.Web.Services;

public class ExpiryReminderService(AppDbContext db, NotificationService notifications, AccountAccess accounts, TimeProvider clock, AuditService audit)
{
    public Task<ReminderRun?> LastRunAsync() => db.Set<ReminderRun>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1);
    public static string Prefix(int id) => $"expiry:{id}:";
    public static async Task SupersedeAsync(AppDbContext db, int licenseId, string currentVersion, DateTime now)
    {
        string prefix = Prefix(licenseId), current = prefix + currentVersion + ":";
        await db.Notifications.Where(x => x.EventKey.StartsWith(prefix) && !x.EventKey.StartsWith(current) && x.SupersededAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.SupersededAtUtc, now).SetProperty(x => x.ReadAtUtc, x => x.ReadAtUtc ?? now));
    }
    public async Task<ReminderRun> ProcessAsync(CancellationToken cancellation = default, string actor = "system:expiry-reminders")
    {
        // SQLite's immediate transaction serializes manual and worker runs, across independent scopes/processes.
        await using var tx = await db.Database.BeginTransactionAsync(cancellation);
        var state = await db.Set<ReminderRun>().SingleOrDefaultAsync(x => x.Id == 1, cancellation);
        if (state is null) { state = new() { Id = 1 }; db.Add(state); }
        DateTime now = clock.GetUtcNow().UtcDateTime;
        state.LastStartedUtc = now; state.GeneratedCount = 0;
        var rows = db.Licenses.AsNoTracking().Include(x => x.OrderItem.Order).Where(x => x.IsActive && x.ExpiresAtUtc.HasValue &&
            x.ExpiresAtUtc <= now.AddDays(7) && x.OrderItem.Order.PaymentStatus == OrderPaymentStatus.Paid);
        // A persisted round-robin cursor also progresses past blocked owners and already-notified licenses.
        var items = await rows.Where(x => x.LicenseId > state.LastLicenseId).OrderBy(x => x.LicenseId).Take(200).ToListAsync(cancellation);
        if (items.Count == 0 && state.LastLicenseId > 0)
        {
            state.LastLicenseId = 0;
            items = await rows.OrderBy(x => x.LicenseId).Take(200).ToListAsync(cancellation);
        }
        var active = new Dictionary<string, bool>();
        foreach (var license in items)
        {
            string owner = license.OrderItem.Order.ClientId;
            state.LastLicenseId = license.LicenseId;
            if (!active.TryGetValue(owner, out bool available)) active[owner] = available = await accounts.IsActiveAsync(owner);
            if (!available) continue;
            await SupersedeAsync(db, license.LicenseId, license.ExpiryVersion, now);
            var kind = license.ExpiresAtUtc <= now ? ExpiryReminderKind.Expired : license.ExpiresAtUtc <= now.AddDays(1) ? ExpiryReminderKind.OneDay : ExpiryReminderKind.SevenDays;
            string currentPrefix = Prefix(license.LicenseId) + license.ExpiryVersion + ":";
            string eventKey = currentPrefix + kind;
            // A newer window supersedes earlier unread reminders for this same expiry too.
            await db.Notifications.Where(x => x.EventKey.StartsWith(currentPrefix) && x.EventKey != eventKey && x.SupersededAtUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.SupersededAtUtc, now).SetProperty(x => x.ReadAtUtc, x => x.ReadAtUtc ?? now), cancellation);
            if (await db.Set<LicenseReminder>().AnyAsync(x => x.LicenseId == license.LicenseId && x.ExpiryVersion == license.ExpiryVersion && x.Kind == kind, cancellation)) continue;
            string timing = kind == ExpiryReminderKind.Expired ? "has expired" : kind == ExpiryReminderKind.OneDay ? "expires within one day" : "expires within seven days";
            await notifications.QueueAsync(owner, eventKey, kind == ExpiryReminderKind.Expired ? "License expired" : "License expiring soon",
                $"{license.OrderItem.ProductName}: your license {timing}. Review your renewal options.", $"/Licenses/Details/{license.LicenseId}");
            db.Add(new LicenseReminder { LicenseId = license.LicenseId, ExpiryVersion = license.ExpiryVersion, Kind = kind, ExpiresAtUtc = license.ExpiresAtUtc!.Value, CreatedAtUtc = now });
            state.GeneratedCount++;
        }
        if (items.Count < 200) state.LastLicenseId = 0;
        state.Outcome = items.Count == 200 ? "Completed batch; more licenses checked next run" : "Completed";
        state.LastCompletedUtc = clock.GetUtcNow().UtcDateTime;
        audit.Record("Reminders.Checked", "ReminderRun", "1", "Expiry reminder check", "",
            $"Generated={state.GeneratedCount}; Cursor={state.LastLicenseId}; Outcome={state.Outcome}", systemActor: actor);
        await db.SaveChangesAsync(cancellation); await tx.CommitAsync(cancellation); return state;
    }
    public async Task RecordFailureAsync(CancellationToken cancellation)
    {
        db.ChangeTracker.Clear();
        var state = await db.Set<ReminderRun>().SingleOrDefaultAsync(x => x.Id == 1, cancellation);
        if (state is null) { state = new() { Id = 1 }; db.Add(state); }
        state.LastStartedUtc = clock.GetUtcNow().UtcDateTime;
        state.LastCompletedUtc = clock.GetUtcNow().UtcDateTime;
        state.Outcome = "Failed; no partial reminders committed. Retry the check.";
        state.GeneratedCount = 0;
        await db.SaveChangesAsync(cancellation);
    }
}
public class ReminderOptions
{
    public bool Enabled { get; set; }
    public int IntervalMinutes { get; set; } = 60;
}
public class ExpiryReminderWorker(IServiceScopeFactory scopes, IOptions<ReminderOptions> options, TimeProvider clock,
    IHostEnvironment environment, ILogger<ExpiryReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled || environment.IsEnvironment("Testing")) return;
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(Math.Clamp(options.Value.IntervalMinutes, 1, 1440)), clock);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                using var scope = scopes.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<ExpiryReminderService>();
                try { await service.ProcessAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError("Expiry reminder check failed. No partial reminders committed.");
                    try { await service.RecordFailureAsync(stoppingToken); }
                    catch (Exception failure) when (failure is not OperationCanceledException)
                    {
                        logger.LogWarning("Reminder failure status could not be saved. The next scheduled check will retry.");
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
