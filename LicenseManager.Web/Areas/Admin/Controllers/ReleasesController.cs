using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

namespace LicenseManager.Web.Areas.Admin.Controllers;

public class ReleasesController(ReleaseService releases, CatalogService catalog) : AdminController
{
    [HttpGet("admin/products/{productId:int}/releases")]
    public async Task<IActionResult> Index(int productId, ReleaseQuery query)
    {
        if (!ModelState.IsValid) return BadRequest();
        if (await catalog.GetAsync(productId, true) is null) return NotFound();
        return View(await releases.ListAsync(productId, query));
    }
    [HttpGet("admin/products/{productId:int}/releases/create")]
    public async Task<IActionResult> Create(int productId) => await catalog.GetAsync(productId, true) is null ? NotFound() : View(new ReleaseForm());

    [HttpPost("admin/products/{productId:int}/releases/create")]
    public async Task<IActionResult> Create(int productId, ReleaseForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            try { await releases.UploadAsync(productId, form, ct); TempData["Message"]="Draft uploaded."; return RedirectToAction(nameof(Index),new {productId}); }
            catch(BusinessException ex) { ModelState.AddModelError("",ex.Message); }
            catch(DbUpdateException ex) when(ex.InnerException is SqliteException {SqliteErrorCode:19}) { ModelState.AddModelError("", "This product version already exists."); }
        }
        return View(form);
    }
    [HttpGet("admin/releases/{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var r=await releases.GetAsync(id);
        if(r is null) return NotFound();
        return View(new ReleaseForm {VersionLabel=r.VersionLabel,Changelog=r.Changelog});
    }
    [HttpPost("admin/releases/{id:int}/edit")]
    public Task<IActionResult> Edit(int id,ReleaseForm form) => Change(id,"Edit",form);
    [HttpPost("admin/releases/{id:int}/publish")]
    public Task<IActionResult> Publish(int id) => Change(id,"Publish");
    [HttpPost("admin/releases/{id:int}/archive")]
    public Task<IActionResult> Archive(int id) => Change(id,"Archive");
    private async Task<IActionResult> Change(int id,string action,ReleaseForm? form=null)
    {
        var r=await releases.GetAsync(id);
        return r is null ? NotFound() : await RunAsync(()=>releases.ChangeAsync(id,action,form),$"/admin/products/{r.ProductId}/releases");
    }
}
