using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class CurrencySelection(AppDbContext db,CurrencyCatalog currencies,IHttpContextAccessor http)
{
    private Task<string>? current;
    public Task<string> CurrentAsync()=>current??=LoadAsync();
    private async Task<string> LoadAsync()
    {
        var context=http.HttpContext;string? client=context?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        string? code=client is null?null:await db.CartStates.Where(x=>x.ClientId==client).Select(x=>x.Currency).SingleOrDefaultAsync();
        code ??= context?.Request.Cookies["cv-currency"];
        return code is not null && currencies.Supported.Contains(code)?code:"EUR";
    }
}
