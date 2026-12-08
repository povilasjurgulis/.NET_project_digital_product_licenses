using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LicenseManager.Web.Controllers;

[ApiController, EnableRateLimiting("Integration"), ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class IntegrationController(IntegrationService integration) : ControllerBase
{
    private string Owner=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("api/v1/catalog"), AllowAnonymous]
    public async Task<IActionResult> Catalog([FromQuery] IntegrationQuery query,string currency="EUR")
    { try{return Ok(await integration.CatalogAsync(query,currency));} catch(BusinessException e){return Problem(statusCode:400,title:e.Message);} }
    [HttpGet("api/v1/licenses"), Authorize(Policy="licenses:read")]
    public async Task<IActionResult> Licenses([FromQuery] IntegrationQuery query)=>Ok(await integration.LicensesAsync(Owner,query));
    [HttpGet("api/v1/orders"), Authorize(Policy="orders:read")]
    public async Task<IActionResult> Orders([FromQuery] IntegrationQuery query)=>Ok(await integration.OrdersAsync(Owner,query));
    [HttpPost("api/v1/licenses/validate"), Authorize(Policy="licenses:validate")]
    public async Task<IActionResult> Validate([FromBody] LicenseValidation body)=>Ok(new{valid=await integration.ValidateAsync(Owner,body.LicenseKey)});
}
public class LicenseValidation
{
    [Required,StringLength(128)] public string LicenseKey {get;set;}="";
}
