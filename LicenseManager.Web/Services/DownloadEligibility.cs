namespace LicenseManager.Web.Services;

public static class DownloadEligibility
{
    public static DownloadResult? Check(bool active, DateTime? expires, int count, int limit,
        OrderPaymentStatus status, OrderOrigin origin, DateTime now)
    {
        if (status != OrderPaymentStatus.Paid || origin is not (OrderOrigin.Purchase or OrderOrigin.AdminGrant)) return DownloadResult.InvalidLicense;
        if (!active) return DownloadResult.Suspended;
        if (expires.HasValue && expires <= now) return DownloadResult.Expired;
        if (count >= limit) return DownloadResult.LimitReached;
        return null;
    }

    public static DownloadResult? Check(License license, DateTime now) => Check(license.IsActive, license.ExpiresAtUtc,
        license.DownloadCount, license.DownloadLimit, license.OrderItem.Order.PaymentStatus, license.OrderItem.Order.Origin, now);
}
