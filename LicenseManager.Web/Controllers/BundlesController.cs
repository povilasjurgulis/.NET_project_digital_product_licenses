using System.Security.Claims;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class BundlesController(BundleService bundles,CurrencySelection selection) : Controller
{
    [HttpGet("bundles")]
    public async Task<IActionResult> Index(SearchQuery query)=>ModelState.IsValid?View(await bundles.ListAsync(query)):BadRequest();
    [HttpGet("bundles/{id:int}")]
    public async Task<IActionResult> Details(int id){var bundle=await bundles.GetAsync(id);return bundle is null?NotFound():View(bundle);}
    [Authorize,HttpPost("cart/bundles/{id:int}")]
    public async Task<IActionResult> Add(int id)
    {
        try{await bundles.AddAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!,id,await selection.CurrentAsync());TempData["Message"]="Bundle added to cart.";TempData["CartAdded"]=true;}
        catch(BusinessException e){TempData["Message"]=e.Message;}
        return RedirectToAction("Details",new{id});
    }
    [Authorize,HttpPost("cart/bundles/{id:int}/remove")]
    public async Task<IActionResult> Remove(int id){await bundles.RemoveAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!,id);return RedirectToAction("Index","Cart");}
}
