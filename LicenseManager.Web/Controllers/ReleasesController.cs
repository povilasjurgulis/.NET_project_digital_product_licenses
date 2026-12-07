using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

public class ReleasesController(ReleaseService releases, CatalogService catalog) : Controller
{
    [HttpGet("products/{productId:int}/releases")]
    public async Task<IActionResult> Index(int productId, SearchQuery query)
    {
        if(!ModelState.IsValid) return BadRequest();
        if(await catalog.GetAsync(productId) is null) return NotFound();
        return View(await releases.PublicAsync(productId,query));
    }
}
