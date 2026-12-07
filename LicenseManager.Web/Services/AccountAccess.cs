using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class AccountAccess(AppDbContext db, TimeProvider clock)
{
    public Task<bool> IsActiveAsync(string id)
    {
        var now = clock.GetUtcNow();
        // SQLite cannot order DateTimeOffset server-side; compare the single user's value in memory.
        return ActiveAsync(id, now);
    }
    private async Task<bool> ActiveAsync(string id, DateTimeOffset now)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        return user is not null && (!user.LockoutEnd.HasValue || user.LockoutEnd <= now);
    }
    public static async Task ValidateCookieAsync(CookieValidatePrincipalContext context)
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal?.Identity?.IsAuthenticated != true) return;
        var services = context.HttpContext.RequestServices;
        string? id = context.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id is null || !await services.GetRequiredService<AccountAccess>().IsActiveAsync(id))
        {
            context.RejectPrincipal(); await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme); return;
        }
        var manager = services.GetRequiredService<UserManager<IdentityUser>>();
        var user = (await manager.FindByIdAsync(id))!;
        var roles = await manager.GetRolesAsync(user);
        if (!roles.Order().SequenceEqual(context.Principal.FindAll(ClaimTypes.Role).Select(x => x.Value).Order()))
        {
            context.ReplacePrincipal(await services.GetRequiredService<IUserClaimsPrincipalFactory<IdentityUser>>().CreateAsync(user));
            context.ShouldRenew = true;
        }
    }
}
