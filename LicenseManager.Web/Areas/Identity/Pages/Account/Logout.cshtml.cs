using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LicenseManager.Web.Areas.Identity.Pages.Account;

public class LogoutModel(SignInManager<IdentityUser> signIn) : PageModel
{
    public async Task<IActionResult> OnPostAsync(string? returnUrl=null)
    {
        await signIn.SignOutAsync();
        return LocalRedirect(returnUrl is not null && Url.IsLocalUrl(returnUrl)?returnUrl:"/Products");
    }
}
