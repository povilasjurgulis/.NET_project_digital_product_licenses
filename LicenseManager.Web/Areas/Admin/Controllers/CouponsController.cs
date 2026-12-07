using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/coupons")]
public class CouponsController(CouponAdminService coupons) : AdminController
{
    [HttpGet("")] public async Task<IActionResult> Index(SearchQuery query) => !ModelState.IsValid ? BadRequest() : View(await coupons.ListAsync(query));
    [HttpGet("create")] public IActionResult New() => View("Form", new CouponForm());
    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var c = await coupons.GetAsync(id); if (c is null) return NotFound();
        ViewData["CouponId"] = id;
        return View("Form", new CouponForm { Code=c.Code, Kind=c.Kind, Value=c.Value, StartsAtUtc=c.StartsAtUtc, EndsAtUtc=c.EndsAtUtc,
            MinimumTotal=c.MinimumTotal, GlobalLimit=c.GlobalLimit, PerClientLimit=c.PerClientLimit, ProductId=c.ProductId, CategoryId=c.CategoryId });
    }
    [HttpPost("")] public Task<IActionResult> Create(CouponForm form) => Save(null, form);
    [HttpPost("{id:int}/edit")] public Task<IActionResult> Edit(int id, CouponForm form) => Save(id, form);
    [HttpPost("{id:int}/activate")] public Task<IActionResult> Activate(int id, string reason) => RunAsync(() => coupons.ToggleAsync(id, true, reason), "/admin/coupons");
    [HttpPost("{id:int}/deactivate")] public Task<IActionResult> Deactivate(int id, string reason) => RunAsync(() => coupons.ToggleAsync(id, false, reason), "/admin/coupons");
    private async Task<IActionResult> Save(int? id, CouponForm form)
    {
        if (ModelState.IsValid)
        {
            try { await coupons.SaveAsync(id, form); return RedirectToAction(nameof(Index)); }
            catch (BusinessException ex) { ModelState.AddModelError("", ex.Message); }
            catch (Microsoft.EntityFrameworkCore.DbUpdateException) { ModelState.AddModelError("", "This code is already in use."); }
        }
        ViewData["CouponId"] = id; return View("Form", form);
    }
}
