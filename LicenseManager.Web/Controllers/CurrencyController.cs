using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[AutoValidateAntiforgeryToken]
public class CurrencyController(CurrencyCatalog currencies,CartService cart):Controller
{
    [HttpPost("currency")]
    public async Task<IActionResult> Select(string currency,string? returnUrl)
    {
        try
        {
            currencies.Validate(currency);
            string? client=User.FindFirstValue(ClaimTypes.NameIdentifier);
            if(client is not null)await cart.SwitchCurrencyAsync(client,currency);
            Response.Cookies.Append("cv-currency",currency,new CookieOptions{HttpOnly=true,Secure=Request.IsHttps,SameSite=SameSiteMode.Lax,MaxAge=TimeSpan.FromDays(365),IsEssential=true});
        }
        catch(BusinessException ex){TempData["Message"]=ex.Message;}
        return LocalRedirect(returnUrl is not null && Url.IsLocalUrl(returnUrl)?returnUrl:"/Products");
    }
}
