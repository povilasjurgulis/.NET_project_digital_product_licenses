using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/products")]
public class ProductsController(CatalogService catalog, ProductAdminService products) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CatalogQuery query) => !ModelState.IsValid ? BadRequest() : View(await catalog.ListAsync(query, true));

    [HttpGet("create")]
    public async Task<IActionResult> Create()
    {
        var form = new CreateProductViewModel { Prices=[new(){Currency="USD",Mode=PriceMode.Automatic},new(){Currency="GBP",Mode=PriceMode.Automatic}] };
        await products.FillChoicesAsync(form);
        return View("Form", form);
    }
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var form = await products.GetFormAsync(id);
        if (form is null) return NotFound();
        await products.FillChoicesAsync(form);
        return View("Form", form);
    }
    [HttpPost("create")]
    public Task<IActionResult> Create(CreateProductViewModel form) => Save(null, form);
    [HttpPost("{id:int}/edit")]
    public Task<IActionResult> Edit(int id, CreateProductViewModel form) => Save(id, form);

    private async Task<IActionResult> Save(int? id, CreateProductViewModel form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                if (id.HasValue) await products.UpdateAsync(id.Value, form); else await products.CreateAsync(form);
                TempData["Message"] = "Product saved.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex) { ModelState.AddModelError("", ex.Message); }
        }
        await products.FillChoicesAsync(form);
        return View("Form", form);
    }
    [HttpPost("{id:int}/archive")]
    public Task<IActionResult> Archive(int id) => RunAsync(() => products.ArchiveAsync(id, true), "/admin/products");
    [HttpPost("{id:int}/restore")]
    public Task<IActionResult> Restore(int id) => RunAsync(() => products.ArchiveAsync(id, false), "/admin/products");
}
