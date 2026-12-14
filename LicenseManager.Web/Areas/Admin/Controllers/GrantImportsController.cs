using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/license-imports")]
public class GrantImportsController(GrantImportService imports) : AdminController
{
    private string Administrator => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("")]
    public async Task<IActionResult> Index(SearchQuery query) => ModelState.IsValid ? View(await imports.ListAsync(Administrator,query)) : BadRequest();
    [HttpGet("sample")]
    public IActionResult Sample() => File(Encoding.UTF8.GetBytes(GrantImportService.Sample),"text/csv; charset=utf-8","license-grants-sample.csv");
    [HttpGet("upload")]
    public IActionResult Upload() => View(new GrantImportUpload());
    [HttpPost("preview"), RequestSizeLimit(1114112), RequestFormLimits(MultipartBodyLengthLimit=1114112)]
    public async Task<IActionResult> Preview(GrantImportUpload form)
    {
        if(ModelState.IsValid)
        {
            try { string id=await imports.PreviewAsync(Administrator,form); return RedirectToAction(nameof(Details),new{id}); }
            catch(BusinessException ex) { ModelState.AddModelError("",ex.Message); }
        }
        return View("Upload",form);
    }
    [HttpGet("{id}")]
    public async Task<IActionResult> Details(string id,[Range(1,1000000)]int page=1)
    {
        if(!ModelState.IsValid)return BadRequest();
        var model=await imports.DetailsAsync(Administrator,id,page);return model is null?NotFound():View(model);
    }
    [HttpPost("{id}/confirm")]
    public async Task<IActionResult> Confirm(string id,[Required]string confirmationToken,bool allowExisting=false)
    {
        if(!ModelState.IsValid)return BadRequest();
        return await RunAsync(()=>imports.ConfirmAsync(Administrator,id,confirmationToken,allowExisting),$"/admin/license-imports/{Uri.EscapeDataString(id)}","Import completed. Licenses were granted once.");
    }
}
