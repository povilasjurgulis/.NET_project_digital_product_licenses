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
    public const string BrowserZoneCookie="cv-browser-zone";
    public static string? SuggestFromTimeZone(string? zone)
    {
        if(string.IsNullOrEmpty(zone) || zone.Length>100 || !TimeZoneInfo.TryFindSystemTimeZoneById(zone,out _))return null;
        if(zone is "Europe/London" or "Europe/Belfast")return "GBP";
        if(zone.StartsWith("Europe/",StringComparison.Ordinal))return "EUR";
        if(zone is "America/New_York" or "America/Chicago" or "America/Denver" or "America/Los_Angeles" or "America/Phoenix" or "America/Anchorage" or "America/Adak" or "America/Detroit" or "America/Boise" or "America/Juneau" or "America/Menominee" or "America/Metlakatla" or "America/Nome" or "America/Sitka" or "America/Yakutat" or "Pacific/Honolulu" ||
            zone.StartsWith("America/Indiana/",StringComparison.Ordinal) || zone.StartsWith("America/Kentucky/",StringComparison.Ordinal) || zone.StartsWith("America/North_Dakota/",StringComparison.Ordinal))return "USD";
        return null; // UTC and other non-regional/unsupported hints retain the locale fallback.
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
        return IsAutomatic?SuggestFromTimeZone(context?.Request.Cookies[BrowserZoneCookie])??Suggest(context?.Request.Headers.AcceptLanguage.ToString()):explicitCode!;
    }
}
