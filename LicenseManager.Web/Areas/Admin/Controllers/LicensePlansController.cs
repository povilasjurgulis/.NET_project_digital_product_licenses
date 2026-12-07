using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/license-plans")]
public class LicensePlansController(LicensePlanService plans) : AdminController
{
    [HttpGet("")] public async Task<IActionResult> Index(SearchQuery query)=>!ModelState.IsValid ? BadRequest() : View(await plans.ListAsync(query));
    [HttpPost("")] public Task<IActionResult> Create(LicensePlanForm form)=>RunAsync(()=>plans.SaveAsync(null,form),"/admin/license-plans");
    [HttpPost("{id:int}/edit")] public Task<IActionResult> Edit(int id,LicensePlanForm form)=>RunAsync(()=>plans.SaveAsync(id,form),"/admin/license-plans");
    [HttpPost("{id:int}/archive")] public Task<IActionResult> Archive(int id)=>RunAsync(()=>plans.SaveAsync(id,null,true),"/admin/license-plans");
}
