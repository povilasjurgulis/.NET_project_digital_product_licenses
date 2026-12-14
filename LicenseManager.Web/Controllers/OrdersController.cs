using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class OrdersController(IPurchaseService purchases, UserManager<IdentityUser> users, PricingService pricing, CurrencySelection selection, CheckoutReviewService review, CatalogService catalog) : Controller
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
        return await CheckoutView(productId,Guid.NewGuid().ToString("N"));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Range(1, int.MaxValue)] int productId, [RegularExpression("^[a-fA-F0-9]{32}$")] string? checkoutKey = null, string? reviewToken = null)
    {
        if (!ModelState.IsValid) return BadRequest();
        checkoutKey ??= Guid.NewGuid().ToString("N");
        try
        {
            var accepted=review.Read(reviewToken,ClientId,productId);
            int? id=await purchases.CreateCheckoutAsync(ClientId,checkoutKey,productId,accepted.Currency,accepted.Fingerprint);
            return id is null?NotFound():RedirectToAction(nameof(Details),new{id});
        }
        catch(BusinessException ex){ModelState.AddModelError("",ex.Message);return await CheckoutView(productId,checkoutKey);}
    }

    private async Task<IActionResult> CheckoutView(int productId,string key)
    {
        try
        {
            var quote=await pricing.QuoteAsync(ClientId,productId,await selection.CurrentAsync());
            return View("Checkout",new LicenseManager.Web.ViewModels.CheckoutPage(quote,key,review.Create(ClientId,productId,quote),productId));
        }
        catch(BusinessException ex){TempData["Message"]=ex.Message;return await catalog.GetAsync(productId) is null?NotFound():RedirectToAction("Details","Products",new{id=productId});}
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
            PurchaseOutcome.Paid => "Order confirmed. Your downloads are ready.",
            PurchaseOutcome.AlreadyPaid => "This order is already confirmed. Your licenses are unchanged.",
            PurchaseOutcome.Cancelled => "Order cancelled.",
            PurchaseOutcome.AlreadyCancelled => "This order is cancelled and cannot be confirmed.",
            PurchaseOutcome.InvalidState => "This order is empty or a product is no longer available.",
            PurchaseOutcome.CouponUnavailable => "The coupon is no longer valid for this offer. Cancel this order and review checkout again.",
            PurchaseOutcome.AccountUnavailable => "Your account is unavailable. Contact support.",
            _ => "Could not save your changes. Check the current status and try again."
        };
        return RedirectToAction(nameof(Details), new { id });
    }
}
