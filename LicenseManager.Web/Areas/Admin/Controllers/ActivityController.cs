using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

public class ActivityController(AdminActivityService activity):AdminController
{
    [HttpGet("admin/activity/unread")]
    public async Task<IActionResult> Unread()=>Json(await activity.CountsAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
    [HttpPost("admin/activity/{kind}/{id:int}/seen")]
    public async Task<IActionResult> Seen(string kind,int id,long version)
    {
        string actor=User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if(!await activity.AcknowledgeAsync(actor,kind,id,version))return NotFound();
        if(Request.Headers.Accept.ToString().Contains("application/json"))return Json(await activity.CountsAsync(actor));
        return LocalRedirect(kind=="Support"?$"/admin/support/{id}":$"/admin/reviews/{id}");
    }
}
