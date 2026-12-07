using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

public class DownloadsController(DownloadService downloads) : AdminController
{
    [HttpGet("admin/downloads")]
    public async Task<IActionResult> Index(DownloadQuery query)=>!ModelState.IsValid ? BadRequest() : View("/Views/Downloads/History.cshtml",await downloads.HistoryAsync("",query,true));
}
