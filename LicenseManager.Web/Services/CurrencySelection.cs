using System.Security.Claims;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
namespace LicenseManager.Web.Services;
public class CurrencySelection(AppDbContext db,CurrencyCatalog currencies,IHttpContextAccessor http)
{
    private Task<string>? current;
    public bool IsAutomatic {get;private set;}
    public Task<string> CurrentAsync()=>current??=LoadAsync();
    public static string Suggest(string? languages)
    {
        if(string.IsNullOrWhiteSpace(languages))return "EUR";
        try{
            var candidates=languages.Split(',').Take(20).Select(x=>x.Trim().Split(';')).Select(x=>new{Locale=x[0],Weight=x.Length==1?1m:decimal.TryParse(x[1].Replace("q=",""),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var q)?q:0m}).Where(x=>x.Weight>0).ToList();
            if(candidates.Count==0)return "EUR";
            var codes=candidates.Where(x=>x.Weight==candidates.Max(y=>y.Weight)).Select(x=>{
                var culture=CultureInfo.GetCultureInfo(x.Locale);if(culture.IsNeutralCulture || !x.Locale.Contains('-'))return "EUR";
                string region=new RegionInfo(culture.Name).TwoLetterISORegionName;return region=="US"?"USD":region=="GB"?"GBP":"EUR";
            }).Distinct().ToList();return codes.Count==1?codes[0]:"EUR";
        }catch(ArgumentException){return "EUR";}
    }
    private async Task<string> LoadAsync()
    {
        var context=http.HttpContext;string? client=context?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var preference=client is null?null:await db.Set<CurrencyPreference>().AsNoTracking().SingleOrDefaultAsync(x=>x.ClientId==client);
        string? explicitCode=preference is not null?preference.Currency:context?.Request.Cookies["cv-currency"];
        IsAutomatic=explicitCode is null || !currencies.Supported.Contains(explicitCode);
        if(client is not null && (await db.CartItems.AnyAsync(x=>x.ClientId==client) || await db.Set<BundleCartItem>().AnyAsync(x=>x.ClientId==client))){
            var cart=await db.CartStates.AsNoTracking().SingleOrDefaultAsync(x=>x.ClientId==client);
            if(cart is not null)return currencies.Validate(cart.Currency);
        }
        return IsAutomatic?Suggest(context?.Request.Headers.AcceptLanguage.ToString()):explicitCode!;
    }
}
