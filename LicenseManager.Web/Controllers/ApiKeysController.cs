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
    [HttpGet("settings/api-keys/{id:int}/rotate")]
    public async Task<IActionResult> Rotate(int id)
    {
        var key = await keys.RotationKeyAsync(Owner,id); if(key is null)return NotFound();
        return View(new ApiKeyRotationPage(key,new(){Name=key.Name,Scopes=key.Scopes.Split(' ')}));
    }
    [HttpPost("settings/api-keys/{id:int}/rotate")]
    public async Task<IActionResult> Rotate(int id,ApiKeyRotationForm form)
    {
        var key=await keys.RotationKeyAsync(Owner,id);if(key is null)return NotFound();
        if(ModelState.IsValid)
        {
            try{return View("Created",await keys.RotateAsync(Owner,id,form));}
            catch(BusinessException ex){ModelState.AddModelError("",ex.Message);}
        }
        return View(new ApiKeyRotationPage(key,form));
    }
    [HttpGet("settings/api-keys/revoke-all")]
    public IActionResult RevokeAll() => View();
    [HttpPost("settings/api-keys/revoke-all")]
    public async Task<IActionResult> RevokeAll(bool confirmed)
    {
        try{int count=await keys.RevokeAllAsync(Owner,confirmed);TempData["Message"]=$"Revoked {count} API keys.";return RedirectToAction(nameof(Index));}
        catch(BusinessException ex){ModelState.AddModelError("",ex.Message);return View();}
    }
}
