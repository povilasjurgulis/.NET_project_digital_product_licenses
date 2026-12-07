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
    public async Task<IActionResult> Create([Range(1, int.MaxValue)] int productId)
    {
        if (!ModelState.IsValid) return BadRequest();
        int? id = await purchases.CreateOrderAsync(ClientId, productId);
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
            PurchaseOutcome.Paid => "Mokėjimas imituotas. Licencijos išduotos.",
            PurchaseOutcome.AlreadyPaid => "Užsakymas jau apmokėtas. Licencijos nepakeistos.",
            PurchaseOutcome.Cancelled => "Užsakymas atšauktas.",
            PurchaseOutcome.AlreadyCancelled => "Užsakymas jau atšauktas. Apmokėti jo negalima.",
            PurchaseOutcome.InvalidState => "Tuščio užsakymo apmokėti negalima.",
            _ => "Veiksmo išsaugoti nepavyko. Patikrinkite būseną ir bandykite dar kartą."
        };
        return RedirectToAction(nameof(Details), new { id });
    }
}
