using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/categories")]
public class CategoriesController(CategoryService categories) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(SearchQuery query) => !ModelState.IsValid ? BadRequest() : View(await categories.ListAsync(query));
    [HttpPost("create")]
    public Task<IActionResult> Create(CategoryForm form) => RunAsync(() => categories.SaveAsync(null, form.Name), "/admin/categories");
    [HttpPost("{id:int}/edit")]
    public Task<IActionResult> Edit(int id, CategoryForm form) => RunAsync(() => categories.SaveAsync(id, form.Name), "/admin/categories");
    [HttpPost("{id:int}/archive")]
    public Task<IActionResult> Archive(int id) => RunAsync(() => categories.SaveAsync(id, "Archyvas", true), "/admin/categories");
}
