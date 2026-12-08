using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class ApiKeysController(ApiKeyService keys) : Controller
{
    private string Owner => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("settings/api-keys")]
    public async Task<IActionResult> Index(ApiKeyQuery query) {
        if(!ModelState.IsValid)return BadRequest();
        query.Page=Math.Clamp(query.Page,1,10000);ViewBag.Query=query;
        return View(await keys.ListAsync(Owner,query));
    }
    [HttpPost("settings/api-keys")]
    public async Task<IActionResult> Create(ApiKeyForm form)
    {
        try { if(!ModelState.IsValid) throw new BusinessException("Check the key name, lifetime and permissions."); return View("Created",await keys.CreateAsync(Owner,form)); }
        catch(BusinessException e) { ModelState.AddModelError("",e.Message); ViewBag.Query=new ApiKeyQuery(); ViewBag.Form=form; return View("Index",await keys.ListAsync(Owner,new())); }
    }
    [HttpPost("settings/api-keys/{id:int}/revoke")]
    public async Task<IActionResult> Revoke(int id) { if(!await keys.RevokeAsync(Owner,id)) return NotFound(); TempData["Message"]="API key revoked."; return RedirectToAction(nameof(Index)); }
}
