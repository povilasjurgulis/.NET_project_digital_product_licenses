using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace LicenseManager.Web.Areas.Admin.Controllers;
[Route("admin/exchange-rates")]
public class ExchangeRatesController(ExchangeRateService rates):AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(){ViewData["Status"]=await rates.StatusAsync();return View(await rates.LatestAsync());}
    [HttpPost("refresh")]
    public Task<IActionResult> Refresh(CancellationToken ct)=>RunAsync(async()=>{bool success=await rates.RefreshAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!,ct);if(!success)throw new BusinessException("Refresh failed. The last successful rate set is unchanged.");},"/admin/exchange-rates","ECB rates refreshed.");
}
