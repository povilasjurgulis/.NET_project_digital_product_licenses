using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using LicenseManager.Web.ViewModels;

namespace LicenseManager.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class LicensesController(LibraryService library, UserManager<IdentityUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        [StringLength(100)] string? search, bool? isActive,
        [Range(1, 1000000)] int page = 1)
    {
        if (!ModelState.IsValid) return BadRequest();
        return View(await library.ListAsync(users.GetUserId(User)!, search?.Trim(), isActive, page));
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, SearchQuery query)
    {
        if(!ModelState.IsValid) return BadRequest();
        var model = await library.DetailsAsync(users.GetUserId(User)!, id, query);
        return model is null ? NotFound() : View(model);
    }
}
