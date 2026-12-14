using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/renewal-offers")]
public class RenewalOffersController(RenewalOfferService offers) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(SearchQuery query) => ModelState.IsValid ? View(await offers.ListAsync(query)) : BadRequest();
    [HttpGet("create")]
    public async Task<IActionResult> Create() { var form = new RenewalOfferForm(); await offers.FillAsync(form); return View("Form", form); }
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var offer = await offers.GetAsync(id); if (offer is null) return NotFound();
        var form = new RenewalOfferForm { Name=offer.Name, LicensePlanId=offer.LicensePlanId, AdditionalDays=offer.AdditionalDays,
            AdditionalDownloads=offer.AdditionalDownloads, Revision=offer.Revision,
            Prices=offer.Prices.Select(x=>new CurrencyPriceInput { Currency=x.Currency, Mode=x.Mode,Amount=x.Mode==PriceMode.Manual?Money.Euros(x.AmountMinor):null }).ToList() };
        await offers.FillAsync(form); return View("Form", form);
    }
    [HttpPost("create")]
    public Task<IActionResult> Create(RenewalOfferForm form) => Save(null, form);
    [HttpPost("{id:int}/edit")]
    public Task<IActionResult> Edit(int id, RenewalOfferForm form) => Save(id, form);
    private async Task<IActionResult> Save(int? id, RenewalOfferForm form)
    {
        if (ModelState.IsValid)
        {
            try { await offers.SaveAsync(id, form); TempData["Message"]="Renewal offer saved."; return RedirectToAction(nameof(Index)); }
            catch (BusinessException ex) { ModelState.AddModelError("", ex.Message); }
        }
        await offers.FillAsync(form); return View("Form", form);
    }
    [HttpPost("{id:int}/archive")]
    public Task<IActionResult> Archive(int id, bool archived, string reason) => RunAsync(()=>offers.ArchiveAsync(id, archived, reason), "/admin/renewal-offers");
}
