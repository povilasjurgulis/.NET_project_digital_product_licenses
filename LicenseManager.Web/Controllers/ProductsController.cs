using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

public class ProductsController(CatalogService catalog, ReviewService reviews,ProductMediaService media) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CatalogQuery query) =>
        !ModelState.IsValid ? BadRequest() : View(await catalog.ListAsync(query));

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> Details(int id, SearchQuery query)
    {
        if(!ModelState.IsValid)return BadRequest();
        var product = await catalog.GetAsync(id);
        return product is null ? NotFound() : View(new ProductDetailsViewModel(product, await reviews.PublicAsync(id,User.FindFirstValue(ClaimTypes.NameIdentifier),query),await media.PublicAsync(id)));
    }
}
