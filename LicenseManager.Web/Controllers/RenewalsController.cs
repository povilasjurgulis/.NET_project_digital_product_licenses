using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, ResponseCache(NoStore=true, Location=ResponseCacheLocation.None)]
public class RenewalsController(RenewalService renewals, CurrencySelection currency) : Controller
{
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("licenses/{id:int}/renew")]
    public async Task<IActionResult> Index(int id, LicenseManager.Web.ViewModels.SearchQuery query)
    {
        if (await renewals.LicenseAsync(Owner,id) is null) return NotFound();
        if(!ModelState.IsValid)return BadRequest();
        return View(await renewals.OffersAsync(Owner,id,await currency.CurrentAsync(),query));
    }
    [HttpGet("licenses/{id:int}/renew/{offerId:int}")]
    public async Task<IActionResult> Checkout(int id, int offerId)
    {
        if (await renewals.LicenseAsync(Owner,id) is null) return NotFound();
        try { var quote=await renewals.QuoteAsync(Owner,id,offerId,await currency.CurrentAsync()); return View(new LicenseManager.Web.ViewModels.RenewalCheckoutPage(quote,renewals.ReviewToken(Owner,quote))); }
        catch (BusinessException ex) { TempData["Message"]=ex.Message; return RedirectToAction(nameof(Index),new{id}); }
    }
    [HttpPost("licenses/{id:int}/renew")]
    public async Task<IActionResult> Create(int id, [Required] string reviewToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (await renewals.LicenseAsync(Owner,id) is null) return NotFound();
        try { int order=await renewals.CreateAsync(Owner,id,reviewToken); return RedirectToAction("Details","Orders",new{id=order}); }
        catch (BusinessException ex) { TempData["Message"]=ex.Message; return RedirectToAction(nameof(Index),new{id}); }
    }
    [HttpPost("renewals/orders/{id:int}/pay")]
    public async Task<IActionResult> Pay(int id)
    {
        try {
            var result=await renewals.PayAsync(Owner,id); if(result==PurchaseOutcome.NotFound)return NotFound();
            TempData["PurchaseMessage"]=result==PurchaseOutcome.Paid?"Order confirmed. Your renewal benefits are ready.":result==PurchaseOutcome.AlreadyPaid?"This renewal is already confirmed. Benefits were applied once.":result==PurchaseOutcome.Retry?"The database is busy. Check the order status and try payment again; no partial benefits were applied.":"This renewal order is cancelled.";
        }
        catch (BusinessException ex) { TempData["PurchaseMessage"]=ex.Message; }
        return RedirectToAction("Details","Orders",new{id});
    }
    [HttpGet("licenses/{id:int}/renewals")]
    public async Task<IActionResult> History(int id, LicenseManager.Web.ViewModels.RenewalHistoryQuery query)
    {
        if(!ModelState.IsValid)return BadRequest();
        try { var model=await renewals.HistoryAsync(Owner,id,query);return model is null?NotFound():View(model); }
        catch(BusinessException ex){return BadRequest(ex.Message);}
    }
}
