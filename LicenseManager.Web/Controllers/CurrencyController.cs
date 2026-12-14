using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class CurrencyController(CurrencyCatalog currencies,CartService cart,AppDbContext db):Controller
{
    [HttpPost("currency")]
    public async Task<IActionResult> Select(string currency,string? returnUrl,string? browserTimeZone=null,bool detectOnly=false)
    {
        // This records a browser hint only: it never changes a saved choice or cart.
        if(detectOnly){
            if(string.IsNullOrEmpty(browserTimeZone) || browserTimeZone.Length>100 || !System.Text.RegularExpressions.Regex.IsMatch(browserTimeZone,"^[A-Za-z0-9_+/-]+$"))return BadRequest();
            Response.Cookies.Append(CurrencySelection.BrowserZoneCookie,browserTimeZone,new CookieOptions{HttpOnly=true,Secure=Request.IsHttps,SameSite=SameSiteMode.Lax,MaxAge=TimeSpan.FromDays(30),IsEssential=true});
            return NoContent();
        }
        try
        {
            string? client=User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(currency=="auto"){
                if(client is not null){var pref=await db.Set<CurrencyPreference>().FindAsync(client);if(pref is null){pref=new(){ClientId=client};db.Add(pref);}pref.Currency=null;await db.SaveChangesAsync();}
                Response.Cookies.Delete("cv-currency");
                return LocalRedirect(returnUrl is not null && Url.IsLocalUrl(returnUrl)?returnUrl:"/Products");
            }
            currencies.Validate(currency);
            if(client is not null)await cart.SwitchCurrencyAsync(client,currency,remember:true);
            Response.Cookies.Append("cv-currency",currency,new CookieOptions{HttpOnly=true,Secure=Request.IsHttps,SameSite=SameSiteMode.Lax,MaxAge=TimeSpan.FromDays(365),IsEssential=true});
        }
        catch(BusinessException ex){TempData["Message"]=ex.Message;}
        return LocalRedirect(returnUrl is not null && Url.IsLocalUrl(returnUrl)?returnUrl:"/Products");
    }
}
