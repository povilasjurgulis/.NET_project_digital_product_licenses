using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/license-lifecycle")]
public class LifecycleController(LicenseLifecycleService lifecycle, ExpiryReminderService reminders) : AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(LifecycleQuery query)
    {
        if (!ModelState.IsValid) return BadRequest();
        try { return View(await lifecycle.ListAsync(query)); }
        catch (BusinessException ex) { return BadRequest(ex.Message); }
    }
    [HttpPost("run-reminders")]
    public async Task<IActionResult> Run(CancellationToken cancellation)
    {
        try { var result=await reminders.ProcessAsync(cancellation, User.FindFirstValue(ClaimTypes.NameIdentifier)!); TempData["Message"]=$"Reminder check completed: {result.GeneratedCount} new reminders."; }
        catch (Exception ex) when (ex is not OperationCanceledException)
        { await reminders.RecordFailureAsync(cancellation); TempData["Message"]="Reminder check failed. No partial reminders committed; try again."; }
        return RedirectToAction(nameof(Index));
    }
}
