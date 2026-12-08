using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Areas.Admin.Controllers;

[Area("Admin"),Authorize(Roles="Admin"),ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class ReportsController(ReportService reports) : Controller
{
    [HttpGet("admin/dashboard")]
    public async Task<IActionResult> Dashboard()=>View("Index",await reports.ReadAsync(new()));
    [HttpGet("admin/reports")]
    public async Task<IActionResult> Index(ReportQuery query)=>await Display(query,false);
    [HttpGet("admin/reports/export")]
    public async Task<IActionResult> Export(ReportQuery query)=>await Display(query,true);
    private async Task<IActionResult> Display(ReportQuery query,bool export)
    {
        if(!ModelState.IsValid)return BadRequest("Check the report filters.");
        try{var report=await reports.ReadAsync(query);return export?File(ReportService.Csv(report),"text/csv; charset=utf-8","creatorvault-report.csv"):View("Index",report);}
        catch(BusinessException e){return BadRequest(e.Message);}
    }
}
