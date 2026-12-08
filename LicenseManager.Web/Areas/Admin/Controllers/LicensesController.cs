using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/licenses")]
public class LicensesController(LicenseAdminService licenses) : AdminController
{
    [HttpGet("")] public async Task<IActionResult> Index(LicenseAdminQuery query)=>!ModelState.IsValid ? BadRequest() : View(await licenses.ListAsync(query));
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id,SearchQuery query)
    {
        if(!ModelState.IsValid) return BadRequest();
        var model=await licenses.GetAsync(id,query);return model is null ? NotFound() : View(model);
    }
    [HttpGet("grant")] public async Task<IActionResult> Grant(){var form=new GrantLicenseForm();await licenses.FillGrantAsync(form);return View(form);}
    [HttpPost("grant")]
    public async Task<IActionResult> Grant(GrantLicenseForm form)
    {
        if(ModelState.IsValid)
        {
            try { int id=await licenses.GrantAsync(form);TempData["Message"]="License granted with a separate EUR 0.00 order.";return RedirectToAction(nameof(Details),new{id}); }
            catch(BusinessException ex) {ModelState.AddModelError("",ex.Message);}
        }
        await licenses.FillGrantAsync(form);return View(form);
    }
    [HttpPost("{id:int}/suspend")] public Task<IActionResult> Suspend(int id,LicenseChangeForm form)=>Change(id,"Suspend",form);
    [HttpPost("{id:int}/activate")] public Task<IActionResult> Activate(int id,LicenseChangeForm form)=>Change(id,"Activate",form);
    [HttpPost("{id:int}/reset-downloads")] public Task<IActionResult> Reset(int id,LicenseChangeForm form)=>Change(id,"Reset",form);
    [HttpPost("{id:int}/limit")] public Task<IActionResult> Limit(int id,LicenseChangeForm form)=>Change(id,"Limit",form);
    [HttpPost("{id:int}/expiry")] public Task<IActionResult> Expiry(int id,LicenseChangeForm form)=>Change(id,"Expiry",form);
    [HttpPost("bulk")]
    public Task<IActionResult> Bulk(BulkLicenseForm form)=>RunAsync(()=>licenses.BulkAsync(form),"/admin/licenses",$"{form.Action} applied to {form.Ids.Length} licenses.");
    private Task<IActionResult> Change(int id,string action,LicenseChangeForm form)=>RunAsync(()=>licenses.ChangeAsync(id,action,form),$"/admin/licenses/{id}");
}
