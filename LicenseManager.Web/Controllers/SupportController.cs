using System.Security.Claims;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, Route("support")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class SupportController(SupportService support) : Controller
{
    private string Client=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("")] public async Task<IActionResult> Index(SupportQuery query)=>!ModelState.IsValid?BadRequest():View(await support.ListAsync(Client,query));
    [HttpGet("create")]
    public async Task<IActionResult> New(int? licenseId=null,SupportKind kind=SupportKind.General)
    {
        var form=new SupportForm{LicenseId=licenseId,Kind=kind};
        try{await support.FillFormAsync(Client,form);}catch(BusinessException){return NotFound();}
        if(kind==SupportKind.DownloadReset && !licenseId.HasValue){TempData["Message"]="Choose a product in My Library to request a reset.";return RedirectToAction("Index","Licenses");}
        if(licenseId.HasValue && kind==SupportKind.DownloadReset && await support.PendingResetAsync(Client,licenseId.Value) is int pending)return RedirectToAction(nameof(Details),new{id=pending});
        return View("Create",form);
    }
    [HttpPost("")]
    public async Task<IActionResult> Create(SupportForm form)
    {
        try{await support.FillFormAsync(Client,form);}catch(BusinessException){return NotFound();}
        if(form.Kind==SupportKind.DownloadReset)ModelState.Remove(nameof(form.Subject));
        if(ModelState.IsValid)
        {
            try {int id=await support.CreateAsync(Client,form);if(form.Kind==SupportKind.DownloadReset)TempData["Message"]="Download reset requested";return RedirectToAction(nameof(Details),new{id});}
            catch(BusinessException ex) {
                if(form.Kind==SupportKind.DownloadReset && form.LicenseId.HasValue && await support.PendingResetAsync(Client,form.LicenseId.Value) is int pending)return RedirectToAction(nameof(Details),new{id=pending});
                ModelState.AddModelError("",ex.Message);
            }
        }
        return View(form);
    }
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id,SearchQuery query)
    {
        if(!ModelState.IsValid)return BadRequest();
        var model=await support.DetailsAsync(Client,id,query);return model is null?NotFound():View(model);
    }
    [HttpPost("{id:int}/messages")] public Task<IActionResult> Reply(int id,SupportReply form)=>Run(id,()=>support.ReplyAsync(Client,id,form));
    [HttpPost("{id:int}/close")] public Task<IActionResult> Close(int id)=>Run(id,()=>support.CloseAsync(Client,id));
    private async Task<IActionResult> Run(int id,Func<Task> action)
    {
        if(!ModelState.IsValid)return BadRequest();
        if(await support.DetailsAsync(Client,id,new()) is null)return NotFound();
        try {await action();}catch(BusinessException ex){TempData["Message"]=ex.Message;}
        return RedirectToAction(nameof(Details),new{id});
    }
}
