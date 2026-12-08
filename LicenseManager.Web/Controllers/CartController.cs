using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, Route("cart")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CartController(CartService cart, PricingService pricing, IPurchaseService purchases, UserManager<IdentityUser> users,
    CurrencySelection selection,CheckoutReviewService review) : Controller
{
    private string Client => users.GetUserId(User)!;
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var state=await cart.StateAsync(Client);var items=await cart.ListAsync(Client);var bundles=await BundleService.CartAsync(HttpContext.RequestServices.GetRequiredService<AppDbContext>(),Client);
        PriceQuote? quote=null;string? error=null;
        if(items.Count+bundles.Count>0)try{quote=await pricing.QuoteAsync(Client,allowInvalidCoupon:true);}catch(BusinessException ex){error=ex.Message;}
        return View(new CartPage(items,quote,quote?.Currency??(items.Count+bundles.Count==0?await selection.CurrentAsync():state.Currency),quote is not null?quote.CouponCode:state.CouponCode,error){Bundles=bundles});
    }
    [HttpPost("items")]
    public async Task<IActionResult> Add([Range(1, int.MaxValue)] int productId,string? returnUrl)
    {
        if (!ModelState.IsValid) return BadRequest();
        try { await cart.AddAsync(Client, productId,await selection.CurrentAsync()); TempData["Message"] = "Added to cart."; TempData["CartAdded"]=true; }
        catch (BusinessException ex) { TempData["Message"] = ex.Message; }
        return returnUrl is not null && Url.IsLocalUrl(returnUrl)?LocalRedirect(returnUrl):RedirectToAction(nameof(Index));
    }
    [HttpPost("items/{productId:int}/remove")]
    public async Task<IActionResult> Remove(int productId) { await cart.RemoveAsync(Client, productId); return RedirectToAction(nameof(Index)); }
    [HttpPost("clear")]
    public async Task<IActionResult> Clear(){await cart.ClearAsync(Client);return RedirectToAction(nameof(Index));}
    [HttpGet("/checkout")]
    public async Task<IActionResult> Checkout()=>await CheckoutView(Guid.NewGuid().ToString("N"));
    [HttpPost("coupon")]
    public async Task<IActionResult> Coupon([Required, StringLength(40)] string code)
    {
        if(!ModelState.IsValid){TempData["CouponError"]="Enter a coupon code of up to 40 characters.";return RedirectToAction(nameof(Index));}
        TempData["CouponInput"]=code;
        try { await cart.CouponAsync(Client, code); }
        catch (BusinessException ex) { TempData["CouponError"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost("coupon/remove")]
    public async Task<IActionResult> RemoveCoupon() { await cart.CouponAsync(Client, null); return RedirectToAction(nameof(Index)); }
    [HttpPost("/orders")]
    public async Task<IActionResult> Create([Required, RegularExpression("^[a-fA-F0-9]{32}$")] string checkoutKey,string? reviewToken)
    {
        if (!ModelState.IsValid) return BadRequest();
        try
        {
            var accepted=review.Read(reviewToken,Client,null);
            int? id=await purchases.CreateCheckoutAsync(Client,checkoutKey,currency:accepted.Currency,expectedFingerprint:accepted.Fingerprint);
            return RedirectToAction("Details","Orders",new{id});
        }
        catch(BusinessException ex){ModelState.AddModelError("",ex.Message);return await CheckoutView(checkoutKey);}
    }
    private async Task<IActionResult> CheckoutView(string key)
    {
        try {var quote=await pricing.QuoteAsync(Client);return View("Checkout",new CheckoutPage(quote,key,review.Create(Client,null,quote)));}
        catch(BusinessException ex){TempData["CouponError"]=ex.Message;return RedirectToAction(nameof(Index));}
    }
}
