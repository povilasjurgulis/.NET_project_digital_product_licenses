using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

public class ProductsController(CatalogService catalog) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CatalogQuery query) =>
        !ModelState.IsValid ? BadRequest() : View(await catalog.ListAsync(query));

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var product = await catalog.GetAsync(id);
        return product is null ? NotFound() : View(product);
    }
}
