using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/customers")]
public class CustomersController(CustomerService customers) : AdminController
{
    [HttpGet("")] public async Task<IActionResult> Index(SearchQuery query) => !ModelState.IsValid ? BadRequest() : View(await customers.ListAsync(query));
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(string id, SearchQuery query)
    {
        if (!ModelState.IsValid) return BadRequest();
        var model=await customers.DetailsAsync(id,query); return model is null ? NotFound() : View(model);
    }
    [HttpPost("{id}/lock")] public Task<IActionResult> Lock(string id,string reason) => RunAsync(()=>customers.ChangeAsync(id,"Lock",reason),"/admin/customers/"+Uri.EscapeDataString(id));
    [HttpPost("{id}/unlock")] public Task<IActionResult> Unlock(string id,string reason) => RunAsync(()=>customers.ChangeAsync(id,"Unlock",reason),"/admin/customers/"+Uri.EscapeDataString(id));
    [HttpPost("{id}/role")] public Task<IActionResult> Role(string id,string role,string reason) => RunAsync(()=>customers.ChangeAsync(id,"Role",reason,role),"/admin/customers/"+Uri.EscapeDataString(id));
}
