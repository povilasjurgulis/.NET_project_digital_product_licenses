using System.Security.Claims;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/reviews")]
public class ReviewsController(ReviewService reviews):AdminController
{
    [HttpGet("")]public async Task<IActionResult> Index(ReviewQuery query)=>!ModelState.IsValid?BadRequest():View(await reviews.ListAsync(query,User.FindFirstValue(ClaimTypes.NameIdentifier)));
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id){var model=await reviews.GetAsync(id);return model is null?NotFound():View(model);}
    [HttpPost("{id:int}/approve")]public Task<IActionResult> Approve(int id,ReviewModerationForm form)=>RunAsync(()=>reviews.ModerateAsync(id,true,form),"/admin/reviews");
    [HttpPost("{id:int}/reject")]public Task<IActionResult> Reject(int id,ReviewModerationForm form)=>RunAsync(()=>reviews.ModerateAsync(id,false,form),"/admin/reviews");
}
