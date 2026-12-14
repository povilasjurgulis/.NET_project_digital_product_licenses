using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/bundles")]
public class BundlesController(BundleService bundles) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(SearchQuery query)=>ModelState.IsValid?View(await bundles.ListAsync(query,true)):BadRequest();
    [HttpGet("create")]
    public async Task<IActionResult> Create(){var form=new BundleForm();await bundles.FillAsync(form);return View("Form",form);}
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id){var b=await bundles.GetAsync(id,true);if(b is null)return NotFound();
        var f=new BundleForm{Name=b.Name,Description=b.Description,ProductIds=b.Components.Select(x=>x.ProductId).ToArray(),Prices=b.Prices.Select(x=>new CurrencyPriceInput{Currency=x.Currency,Mode=x.Mode,Amount=x.Mode==PriceMode.Manual?Money.Euros(x.AmountMinor):null}).ToList(),Revision=b.Revision};await bundles.FillAsync(f);return View("Form",f);}
    [HttpPost("create")]
    public Task<IActionResult> Create(BundleForm form)=>Save(null,form);
    [HttpPost("{id:int}/edit")]
    public Task<IActionResult> Edit(int id,BundleForm form)=>Save(id,form);
    private async Task<IActionResult> Save(int? id,BundleForm form)
    {
        if(ModelState.IsValid)try{await bundles.SaveAsync(id,form);TempData["Message"]="Bundle saved.";return RedirectToAction(nameof(Index));}
            catch(BusinessException e){ModelState.AddModelError("",e.Message);}
            catch(DbUpdateConcurrencyException){ModelState.AddModelError("","This bundle changed. Reopen it before saving.");}
        await bundles.FillAsync(form);return View("Form",form);
    }
    [HttpPost("{id:int}/archive")]
    public Task<IActionResult> Archive(int id,string reason,bool archived=true)=>RunAsync(()=>bundles.ArchiveAsync(id,reason,archived),"/admin/bundles");
}
