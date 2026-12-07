using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LicenseManager.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel(UserManager<IdentityUser> users,SignInManager<IdentityUser> signIn) : PageModel
{
    [BindProperty] public RegisterInput Input { get; set; }=new();
    public string ReturnUrl { get; private set; }="/Products";
    public void OnGet(string? returnUrl=null)=>ReturnUrl=Local(returnUrl);
    public async Task<IActionResult> OnPostAsync(string? returnUrl=null)
    {
        ReturnUrl=Local(returnUrl);
        if(!ModelState.IsValid) return Page();
        var user=new IdentityUser {UserName=Input.Email.Trim(),Email=Input.Email.Trim()};
        var result=await users.CreateAsync(user,Input.Password);
        if(result.Succeeded)
        {
            if(await signIn.CanSignInAsync(user)) {await signIn.SignInAsync(user,isPersistent:false);return LocalRedirect(ReturnUrl);}
            return RedirectToPage("./RegisterConfirmation",new{email=user.Email,returnUrl=ReturnUrl});
        }
        foreach(var error in result.Errors)
            ModelState.AddModelError("",error.Code.StartsWith("Password",StringComparison.Ordinal)?"Your password must meet the requirements shown below.":"Could not create your account. Check your email or sign in to an existing account.");
        return Page();
    }
    private string Local(string? url)=>url is not null && Url.IsLocalUrl(url)?url:"/Products";
    public class RegisterInput
    {
        [Required,EmailAddress,Display(Name="Email")] public string Email { get; set; }="";
        [Required,StringLength(100,MinimumLength=8),DataType(DataType.Password),Display(Name="Password")] public string Password { get; set; }="";
        [Required,DataType(DataType.Password),Compare(nameof(Password),ErrorMessage="The passwords do not match."),Display(Name="Confirm password")] public string ConfirmPassword { get; set; }="";
    }
}
