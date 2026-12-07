using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdersController(IPurchaseService purchases, UserManager<IdentityUser> users) : Controller
{
    private string ClientId => users.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Index(
        [EnumDataType(typeof(OrderPaymentStatus))] OrderPaymentStatus? status,
        [Range(1, 1000000)] int page = 1)
    {
        if (!ModelState.IsValid) return BadRequest();
        return View(await purchases.GetOrdersAsync(ClientId, status, page));
    }

    [HttpGet]
    public async Task<IActionResult> Checkout([Range(1, int.MaxValue)] int productId)
    {
        if (!ModelState.IsValid) return BadRequest();
        var model = await purchases.GetCheckoutAsync(productId);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Range(1, int.MaxValue)] int productId, [RegularExpression("^[a-fA-F0-9]{32}$")] string? checkoutKey = null)
    {
        if (!ModelState.IsValid) return BadRequest();
        int? id = await purchases.CreateCheckoutAsync(ClientId, checkoutKey ?? Guid.NewGuid().ToString("N"), productId);
        return id is null ? NotFound() : RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await purchases.GetOrderAsync(ClientId, id);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(int id) =>
        ActionResult(await purchases.PayAsync(ClientId, id), id);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id) =>
        ActionResult(await purchases.CancelAsync(ClientId, id), id);

    private IActionResult ActionResult(PurchaseOutcome outcome, int id)
    {
        if (outcome == PurchaseOutcome.NotFound) return NotFound();
        TempData["PurchaseMessage"] = outcome switch
        {
            PurchaseOutcome.Paid => "Payment simulated. Your licenses are ready.",
            PurchaseOutcome.AlreadyPaid => "This order is already paid. Your licenses are unchanged.",
            PurchaseOutcome.Cancelled => "Order cancelled.",
            PurchaseOutcome.AlreadyCancelled => "This order is cancelled and cannot be paid.",
            PurchaseOutcome.InvalidState => "This order is empty or a product is no longer available.",
            PurchaseOutcome.CouponUnavailable => "The coupon is no longer valid for this offer. Cancel this order and review checkout again.",
            PurchaseOutcome.AccountUnavailable => "Your account is unavailable. Contact support.",
            _ => "Could not save your changes. Check the current status and try again."
        };
        return RedirectToAction(nameof(Details), new { id });
    }
}
