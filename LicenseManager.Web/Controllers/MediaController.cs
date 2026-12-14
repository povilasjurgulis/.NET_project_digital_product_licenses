using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Controllers;
public class MediaController(ProductMediaService media,PublicMediaStorage storage):Controller
{
    [HttpGet("media/{id:int}")]
    public Task<IActionResult> File(int id)=>DisplayAsync(id,false,false);
    [HttpGet("media/{id:int}/poster")]
    public Task<IActionResult> Poster(int id)=>DisplayAsync(id,true,false);
    [Microsoft.AspNetCore.Authorization.Authorize(Roles="Admin")]
    [HttpGet("admin/product-media/{id:int}/preview")]
    public Task<IActionResult> Preview(int id)=>DisplayAsync(id,false,true);
    [Microsoft.AspNetCore.Authorization.Authorize(Roles="Admin")]
    [HttpGet("admin/product-media/{id:int}/poster")]
    public Task<IActionResult> PreviewPoster(int id)=>DisplayAsync(id,true,true);
    private async Task<IActionResult> DisplayAsync(int id,bool poster,bool admin)
    {
        var row=await media.FindAsync(id,admin);if(row is null)return NotFound();
        var file=storage.Open(poster?row.PosterKey:row.StorageKey);if(file is null)return NotFound();
        Response.Headers.XContentTypeOptions="nosniff";Response.Headers.CacheControl=admin?"private, no-store":"public, max-age=60";
        return new FileStreamResult(file,poster?"image/webp":row.ContentType){EnableRangeProcessing=!poster && row.ContentType.StartsWith("video/")};
    }
}
