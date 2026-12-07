using System.Security.Claims;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public record CustomerRow(string Id, string Email, DateTimeOffset? LockoutEnd, bool IsAdmin);
public record CustomerList(List<CustomerRow> Items, SearchQuery Query, bool HasNext);
public record CustomerDetails(CustomerRow Customer, List<Order> Orders, List<License> Licenses, List<SupportTicket> Requests, SearchQuery Query, bool HasNext);

public class CustomerService(AppDbContext db, UserManager<IdentityUser> users, RoleManager<IdentityRole> roles,
    AuditService audit, IHttpContextAccessor http, TimeProvider clock)
{
    public async Task<CustomerList> ListAsync(SearchQuery query)
    {
        var rows = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Email!.Contains(query.Q) || x.Id == query.Q);
        var items = await Project(rows.OrderBy(x => x.Email).ThenBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1)).ToListAsync();
        return new(items.Take(query.PageSize).ToList(), query, items.Count > query.PageSize);
    }
    public async Task<CustomerDetails?> DetailsAsync(string id, SearchQuery query)
    {
        var user = await Project(db.Users.AsNoTracking().Where(x => x.Id == id)).SingleOrDefaultAsync();
        if (user is null) return null;
        var orders = await db.Orders.AsNoTracking().Where(x => x.ClientId == id).OrderByDescending(x => x.OrderId)
            .Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        var licenses = await db.Licenses.AsNoTracking().Include(x => x.OrderItem.Product).Where(x => x.OrderItem.Order.ClientId == id)
            .OrderByDescending(x => x.LicenseId).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        var requests = await db.Set<SupportTicket>().AsNoTracking().Where(x => x.ClientId == id).OrderByDescending(x => x.Id)
            .Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new(user, orders.Take(query.PageSize).ToList(), licenses.Take(query.PageSize).ToList(), requests.Take(query.PageSize).ToList(), query,
            orders.Count>query.PageSize || licenses.Count>query.PageSize || requests.Count>query.PageSize);
    }
    private IQueryable<CustomerRow> Project(IQueryable<IdentityUser> source) => source.Select(u => new CustomerRow(u.Id, u.Email ?? "", u.LockoutEnd,
        db.UserRoles.Any(ur => ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Admin"))));

    public async Task ChangeAsync(string id, string action, string reason, string? role = null)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length>500) throw new BusinessException("Enter a reason (up to 500 characters).");
        string actor = http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new BusinessException("Sign in again.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = await users.FindByIdAsync(id) ?? throw new BusinessException("Customer not found.");
        bool admin = await users.IsInRoleAsync(user, "Admin");
        bool removingAccess = action == "Lock" || action == "Role" && role == "Client";
        if (removingAccess && id == actor) throw new BusinessException("You cannot remove your own administrator access.");
        if (admin && removingAccess)
        {
            var adminUsers = await (from u in db.Users join ur in db.UserRoles on u.Id equals ur.UserId join r in db.Roles on ur.RoleId equals r.Id
                                    where r.Name == "Admin" select u).ToListAsync();
            if (!adminUsers.Any(x => x.Id != id && (!x.LockoutEnd.HasValue || x.LockoutEnd <= clock.GetUtcNow())))
                throw new BusinessException("Keep at least one active administrator.");
        }
        string before = $"Admin={admin}; LockedUntil={user.LockoutEnd:O}";
        switch (action)
        {
            case "Lock":
                Check(await users.SetLockoutEnabledAsync(user, true)); Check(await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue)); break;
            case "Unlock": Check(await users.SetLockoutEndDateAsync(user, null)); Check(await users.ResetAccessFailedCountAsync(user)); break;
            case "Role":
                if (role is not ("Admin" or "Client")) throw new BusinessException("Choose Admin or Client.");
                if (!await roles.RoleExistsAsync(role)) Check(await roles.CreateAsync(new IdentityRole(role)));
                if (role == "Client" && admin) Check(await users.RemoveFromRoleAsync(user, "Admin"));
                if (!await users.IsInRoleAsync(user, role)) Check(await users.AddToRoleAsync(user, role));
                break;
            default: throw new BusinessException("Unknown account action.");
        }
        Check(await users.UpdateSecurityStampAsync(user));
        audit.Record("Customer."+action, "Customer", id, reason, before, $"Admin={await users.IsInRoleAsync(user,"Admin")}; LockedUntil={user.LockoutEnd:O}");
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new BusinessException("Could not update this account. Refresh and try again.");
    }
}
