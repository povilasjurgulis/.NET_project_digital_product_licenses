using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class AdminController : Controller
{
    protected async Task<IActionResult> RunAsync(Func<Task> action, string returnUrl, string success = "Changes saved.")
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        try { await action(); TempData["Message"] = success; }
        catch (BusinessException ex) { TempData["Message"] = ex.Message; }
        catch (DbUpdateConcurrencyException) { TempData["Message"] = "This record has changed. Refresh the page and try again."; }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteErrorCode: 19 })
        { TempData["Message"] = "This record conflicts with existing data. Check its name, version and related records."; }
        return LocalRedirect(returnUrl);
    }
}
