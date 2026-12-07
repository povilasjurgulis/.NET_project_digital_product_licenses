using System.Security.Claims;
using LicenseManager.Web.Services;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LicenseManager.Web.Areas.Admin.Controllers;

[Route("admin/support")]
public class SupportController(SupportService support) : AdminController
{
    private string Actor=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("")] public async Task<IActionResult> Index(SupportQuery query)=>!ModelState.IsValid?BadRequest():View("/Views/Support/Index.cshtml",await support.ListAsync(Actor,query,true));
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id,SearchQuery query)
    {
        if(!ModelState.IsValid)return BadRequest();
        var model=await support.DetailsAsync(Actor,id,query,true);return model is null?NotFound():View("/Views/Support/Details.cshtml",model);
    }
    [HttpPost("{id:int}/messages")] public Task<IActionResult> Reply(int id,SupportReply form)=>RunAsync(()=>support.ReplyAsync(Actor,id,form,true),$"/admin/support/{id}");
    [HttpPost("{id:int}/status")] public Task<IActionResult> Status(int id,SupportDecisionForm form)=>Change(id,"Status",form);
    [HttpPost("{id:int}/approve-reset")] public Task<IActionResult> Approve(int id,SupportDecisionForm form)=>Change(id,"Approve",form);
    [HttpPost("{id:int}/reject-reset")] public Task<IActionResult> Reject(int id,SupportDecisionForm form)=>Change(id,"Reject",form);
    private Task<IActionResult> Change(int id,string action,SupportDecisionForm form)=>RunAsync(()=>support.ChangeAsync(Actor,id,action,form),$"/admin/support/{id}");
}
