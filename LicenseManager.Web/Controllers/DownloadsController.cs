using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class DownloadsController(DownloadService downloads,UserManager<IdentityUser> users) : Controller
{
    private string Client=>users.GetUserId(User)!;
    private string? Ip=>HttpContext.Connection.RemoteIpAddress?.ToString();
    [HttpPost("licenses/{id:int}/download-tickets"),ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(int id,[Range(1,int.MaxValue)] int? releaseId = null, bool fromLibrary = false)
    {
        Response.Headers["Referrer-Policy"]="no-referrer";
        if(!ModelState.IsValid) return BadRequest();
        var result=await downloads.IssueAsync(Client,id,releaseId,Ip);
        if(result.Token is not null) return RedirectToAction(nameof(Download),new{ticket=result.Token});
        if(result.Failure==DownloadResult.InvalidLicense) return NotFound();
        TempData["Message"]=DownloadMessages.Describe(result.Failure!.Value);
        if(fromLibrary) return RedirectToAction("Index", "Licenses");
        return RedirectToAction("Details","Licenses",new{id});
    }
    [HttpGet("downloads/{ticket}")]
    public async Task<IActionResult> Download(string ticket)
    {
        Response.Headers["Referrer-Policy"]="no-referrer";
        var result=await downloads.ConsumeAsync(Client,ticket,Ip);
        if(result.Stream is not null) return File(result.Stream,"application/zip",result.FileName,enableRangeProcessing:false);
        Response.StatusCode=result.Result is DownloadResult.InvalidTicket or DownloadResult.InvalidLicense ? 404 :
            result.Result is DownloadResult.Busy or DownloadResult.MissingFile ? 503 : 409;
        return View("Denied",result.Result);
    }
    [HttpHead("downloads/{ticket}")]
    public IActionResult Head()=>StatusCode(StatusCodes.Status405MethodNotAllowed);
    [HttpGet("downloads/history")]
    public async Task<IActionResult> History(DownloadQuery query)=>!ModelState.IsValid ? BadRequest() : View(await downloads.HistoryAsync(Client,query));
}
