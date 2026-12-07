using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, Route("notifications")]
[ResponseCache(NoStore=true,Location=ResponseCacheLocation.None)]
public class NotificationsController(NotificationService notifications) : Controller
{
    private string Client=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("")] public async Task<IActionResult> Index(NotificationQuery query)=>!ModelState.IsValid?BadRequest():View(await notifications.ListAsync(Client,query));
    [HttpPost("{id:long}/read")]
    public async Task<IActionResult> Read(long id)=>await notifications.ReadAsync(Client,id)?RedirectToAction(nameof(Index)):NotFound();
    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(){await notifications.ReadAllAsync(Client);return RedirectToAction(nameof(Index));}
}
