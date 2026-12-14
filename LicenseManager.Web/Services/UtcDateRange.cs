namespace LicenseManager.Web.Services;

// Calendar-date filters are UTC boundaries. Do not silently hide a time component in date-only controls.
public static class UtcDateRange
{
    public static void Validate(DateTime? from, DateTime? to, int? maximumDays = null)
    {
        if (from?.TimeOfDay > TimeSpan.Zero || to?.TimeOfDay > TimeSpan.Zero)
            throw new BusinessException("Enter UTC calendar dates without a time component.");
        if (from.HasValue && to.HasValue && to <= from)
            throw new BusinessException("The end date must be after the start date (UTC, exclusive).");
        if (maximumDays.HasValue && (!from.HasValue || !to.HasValue || (to.Value - from.Value).TotalDays > maximumDays))
            throw new BusinessException($"Choose a UTC date range of 1–{maximumDays} days. The end date is exclusive.");
    }
}
