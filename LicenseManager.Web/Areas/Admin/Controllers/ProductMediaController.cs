using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Areas.Admin.Controllers;
[Route("admin/products/{productId:int}/media")]
public class ProductMediaController(ProductMediaService media):AdminController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(int productId,int? edit)
    {
        var form=new MediaForm();if(!await media.FillAsync(productId,form))return NotFound();
        form.Revision=form.Product.MediaRevision;
        if(edit.HasValue){var row=form.Items.SingleOrDefault(x=>x.Id==edit);if(row is null)return NotFound();form.Id=row.Id;form.Cover=row.IsCover;form.Title=row.Title;form.Caption=row.Caption;form.AltText=row.AltText;form.Published=row.IsPublished;}
        return View(form);
    }
    [HttpPost("")]
    [RequestSizeLimit(106954752),RequestFormLimits(MultipartBodyLengthLimit=106954752)]
    public async Task<IActionResult> Save(int productId,MediaForm form,CancellationToken ct)
    {
        if(ModelState.IsValid){try{await media.SaveAsync(productId,form,ct);TempData["Message"]="Product media saved.";return RedirectToAction(nameof(Index),new{productId});}
        catch(BusinessException ex){ModelState.AddModelError("",ex.Message);}catch(Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException){ModelState.AddModelError("","Product media changed. Refresh and review it again.");}}
        if(!await media.FillAsync(productId,form))return NotFound();return View("Index",form);
    }
    [HttpPost("{id:int}/remove")]
    public Task<IActionResult> Remove(int productId,int id,string revision)=>RunAsync(()=>media.RemoveAsync(productId,id,revision),$"/admin/products/{productId}/media");
    [HttpPost("default-cover")]
    public Task<IActionResult> DefaultCover(int productId,string revision)=>RunAsync(()=>media.DefaultCoverAsync(productId,revision),$"/admin/products/{productId}/media");
    [HttpPost("{id:int}/move")]
    public Task<IActionResult> Move(int productId,int id,string revision,bool up)=>RunAsync(()=>media.MoveAsync(productId,id,revision,up),$"/admin/products/{productId}/media");
}
