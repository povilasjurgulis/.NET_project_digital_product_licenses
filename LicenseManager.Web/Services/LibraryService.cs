using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class LibraryService(IPurchaseService purchases, AppDbContext db, ReleaseService releases, TimeProvider clock)
{
    public async Task<LicenseListViewModel> ListAsync(string client, string? search, bool? isActive, int page)
    {
        var model = await purchases.GetLicensesAsync(client, search, isActive, page);
        await DescribeAsync(model.Items);
        return model;
    }

    public async Task<ClientLicenseDetailsViewModel?> DetailsAsync(string client, int id, SearchQuery query)
    {
        var license = await purchases.GetLicenseAsync(client, id);
        if (license is null) return null;
        await DescribeAsync(new[] { license });
        return new() { License = license, Releases = await releases.PublicAsync(license.ProductId, query) };
    }

    private async Task DescribeAsync(IEnumerable<MyLicenseViewModel> licenses)
    {
        var items = licenses.ToList();
        int[] products = items.Select(x => x.ProductId).Distinct().ToArray();
        // Same latest-first ordering as ReleaseService.PublicAsync; at most one result per product on this page.
        var latest = await db.ProductReleases.AsNoTracking()
            .Where(x => products.Contains(x.ProductId) && x.Status == ReleaseStatus.Published)
            .GroupBy(x => x.ProductId).Select(g => new { ProductId = g.Key, ReleaseId = g.Max(x => x.Id) })
            .ToDictionaryAsync(x => x.ProductId, x => x.ReleaseId);
        int[] licenseIds=items.Select(x=>x.LicenseId).ToArray();
        var pending=await db.Set<SupportTicket>().AsNoTracking().Where(x=>x.LicenseId.HasValue && licenseIds.Contains(x.LicenseId.Value) && x.Kind==SupportKind.DownloadReset && x.Decision==ResetDecision.Pending)
            .ToDictionaryAsync(x=>x.LicenseId!.Value,x=>x.Id);
        DateTime now = clock.GetUtcNow().UtcDateTime;
        foreach (var license in items)
        {
            license.PendingResetId=pending.TryGetValue(license.LicenseId,out int requestId)?requestId:null;
            license.ExpiryNotice = license.ExpiresAtUtc > now && license.ExpiresAtUtc <= now.AddDays(7) ? $"Expires {license.ExpiresAtUtc:dd MMM yyyy HH:mm} UTC. Review renewal options." : null;
            int? release = latest.TryGetValue(license.ProductId, out int id) ? id : null;
            var failure = DownloadEligibility.Check(license.IsActive, license.ExpiresAtUtc, license.DownloadCount,
                license.DownloadLimit, OrderPaymentStatus.Paid, license.Origin, now);
            string status = failure switch
            {
                DownloadResult.Suspended => "Suspended", DownloadResult.Expired => "Expired",
                DownloadResult.LimitReached => "Limit reached", DownloadResult.InvalidLicense => "Unavailable", _ => "Active"
            };
            license.Download = new DownloadAvailability(release, Math.Max(0, license.DownloadLimit - license.DownloadCount), status,
                failure.HasValue ? DownloadMessages.Describe(failure.Value) : release is null ? "No published release yet." : null,
                failure == DownloadResult.LimitReached && license.DownloadLimit > 0);
        }
    }
}
