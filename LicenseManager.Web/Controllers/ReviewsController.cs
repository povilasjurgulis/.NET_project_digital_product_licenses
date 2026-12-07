using System.Security.Claims;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Controllers;

[Authorize, AutoValidateAntiforgeryToken]
public class ReviewsController(ReviewService reviews) : Controller
{
    private string Client=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpPost("products/{productId:int}/reviews")]
    public async Task<IActionResult> Create(int productId,ReviewForm form)
    {
        if(!ModelState.IsValid)return BadRequest();
        try {await reviews.CreateAsync(Client,productId,form);TempData["Message"]="Review submitted for moderation.";}
        catch(BusinessException ex){TempData["Message"]=ex.Message;}
        return RedirectToAction("Details","Products",new{id=productId});
    }
    [HttpPost("reviews/{id:int}/edit")]
    public Task<IActionResult> Edit(int id,ReviewForm form)=>Change(id,form);
    [HttpPost("reviews/{id:int}/delete")]
    public Task<IActionResult> Delete(int id)=>Change(id,null);
    private async Task<IActionResult> Change(int id,ReviewForm? form)
    {
        if(!ModelState.IsValid)return BadRequest();
        int? product=await reviews.EditAsync(Client,id,form);
        if(!product.HasValue)return NotFound();
        TempData["Message"]=form is null?"Review removed.":"Review updated and awaiting moderation.";
        return RedirectToAction("Details","Products",new{id=product});
    }
}
