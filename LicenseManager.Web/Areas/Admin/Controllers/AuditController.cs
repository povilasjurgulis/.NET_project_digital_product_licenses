using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AuditController(AuditReader reader) : Controller
{
    [HttpGet("admin/audit")]
    public async Task<IActionResult> Index(AuditQuery query)
    {
        if (!ModelState.IsValid || query.From > query.To) return BadRequest();
        return View(await reader.ListAsync(query));
    }
}
