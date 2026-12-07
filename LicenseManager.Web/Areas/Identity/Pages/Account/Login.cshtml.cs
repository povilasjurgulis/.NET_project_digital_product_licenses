using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LicenseManager.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<IdentityUser> signIn) : PageModel
{
    [BindProperty] public LoginInput Input { get; set; }=new();
    public string ReturnUrl { get; private set; }="/Products";
    public void OnGet(string? returnUrl=null)=>ReturnUrl=Local(returnUrl);
    public async Task<IActionResult> OnPostAsync(string? returnUrl=null)
    {
        ReturnUrl=Local(returnUrl);
        if(!ModelState.IsValid) return Page();
        var result=await signIn.PasswordSignInAsync(Input.Email.Trim(),Input.Password,Input.RememberMe,lockoutOnFailure:true);
        if(result.Succeeded) return LocalRedirect(ReturnUrl);
        if(result.RequiresTwoFactor) return RedirectToPage("./LoginWith2fa",new{returnUrl=ReturnUrl,rememberMe=Input.RememberMe});
        ModelState.AddModelError("",result.IsLockedOut?"Your account is temporarily locked. Try again later.":"Sign-in failed. Check your email and password.");
        return Page();
    }
    private string Local(string? url)=>url is not null && Url.IsLocalUrl(url)?url:"/Products";
    public class LoginInput
    {
        [Required(ErrorMessage="Enter your email."),EmailAddress,Display(Name="Email")] public string Email { get; set; }="";
        [Required(ErrorMessage="Enter your password."),DataType(DataType.Password),Display(Name="Password")] public string Password { get; set; }="";
        [Display(Name="Remember me")] public bool RememberMe { get; set; }
    }
}
