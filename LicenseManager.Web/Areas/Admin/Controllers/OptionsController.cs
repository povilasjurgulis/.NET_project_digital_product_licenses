using System.ComponentModel.DataAnnotations;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Areas.Admin.Controllers;

public class OptionsController(AppDbContext db):AdminController
{
    [HttpGet("admin/options/products")]
    public async Task<IActionResult> Products([StringLength(100)]string? q)
    {
        if(!ModelState.IsValid)return BadRequest();
        return Json(await db.Products.AsNoTracking().Where(x=>!x.IsArchived && (q==null || x.Name.Contains(q))).OrderBy(x=>x.Name).ThenBy(x=>x.Id).Take(100).Select(x=>new {id=x.Id,name=x.Name}).ToListAsync());
    }
}
