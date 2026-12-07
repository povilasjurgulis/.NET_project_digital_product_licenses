namespace LicenseManager.Web.Services;

public enum PurchaseOutcome
{
    Paid,
    AlreadyPaid,
    Cancelled,
    AlreadyCancelled,
    NotFound,
    InvalidState,
    CouponUnavailable,
    AccountUnavailable,
    Retry
}
