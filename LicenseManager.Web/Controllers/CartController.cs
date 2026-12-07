using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken, Route("cart")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CartController(CartService cart, PricingService pricing, IPurchaseService purchases, UserManager<IdentityUser> users) : Controller
{
    private string Client => users.GetUserId(User)!;
    [HttpGet("")] public async Task<IActionResult> Index() => View(await cart.ListAsync(Client));
    [HttpPost("items")]
    public async Task<IActionResult> Add([Range(1, int.MaxValue)] int productId)
    {
        if (!ModelState.IsValid) return BadRequest();
        try { await cart.AddAsync(Client, productId); TempData["Message"] = "Added to cart."; }
        catch (BusinessException ex) { TempData["Message"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost("items/{productId:int}/remove")]
    public async Task<IActionResult> Remove(int productId) { await cart.RemoveAsync(Client, productId); return RedirectToAction(nameof(Index)); }
    [HttpGet("/checkout")]
    public async Task<IActionResult> Checkout()
    {
        try { return View(await pricing.QuoteAsync(Client)); }
        catch (BusinessException ex) { TempData["Message"] = ex.Message; return RedirectToAction(nameof(Index)); }
    }
    [HttpPost("coupon")]
    public async Task<IActionResult> Coupon([Required, StringLength(40)] string code)
    {
        if (!ModelState.IsValid) return BadRequest();
        try { await cart.CouponAsync(Client, code); TempData["Message"] = "Coupon applied. Review your total at checkout."; }
        catch (BusinessException ex) { TempData["Message"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
    [HttpPost("coupon/remove")]
    public async Task<IActionResult> RemoveCoupon() { await cart.CouponAsync(Client, null); return RedirectToAction(nameof(Index)); }
    [HttpPost("/orders")]
    public async Task<IActionResult> Create([Required, RegularExpression("^[a-fA-F0-9]{32}$")] string checkoutKey)
    {
        if (!ModelState.IsValid) return BadRequest();
        try { int? id = await purchases.CreateCheckoutAsync(Client, checkoutKey); return RedirectToAction("Details", "Orders", new { id }); }
        catch (BusinessException ex) { TempData["Message"] = ex.Message; return RedirectToAction(nameof(Index)); }
    }
}
