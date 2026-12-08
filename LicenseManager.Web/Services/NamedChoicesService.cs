using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

// Bounded display choices. Private customer choices are used only by Admin endpoints/services.
public class NamedChoicesService(AppDbContext db)
{
    public async Task<List<NamedChoice>> ProductsAsync(int? selected=null,string? q=null)=>
        (await db.Products.AsNoTracking().Where(x=>q==null || x.Name.Contains(q)).OrderByDescending(x=>x.Id==selected).ThenBy(x=>x.Name).ThenBy(x=>x.Id)
        .Take(100).Select(x=>new{x.Id,x.Name}).ToListAsync()).Select(x=>new NamedChoice(x.Id.ToString(),x.Name)).ToList();
    public async Task<List<NamedChoice>> CustomersAsync(string? selected=null,string? q=null)=>
        (await db.Users.AsNoTracking().Where(x=>q==null || x.Email!.Contains(q)).OrderByDescending(x=>x.Id==selected).ThenBy(x=>x.Email).ThenBy(x=>x.Id)
        .Take(100).Select(x=>new{x.Id,x.Email}).ToListAsync()).Select(x=>new NamedChoice(x.Id,x.Email??"Customer")).ToList();
    public async Task<List<NamedChoice>> LicensesAsync(string client,bool admin,int? selected=null)=>
        (await db.Licenses.AsNoTracking().Where(x=>admin || x.OrderItem.Order.ClientId==client).OrderByDescending(x=>x.LicenseId==selected).ThenByDescending(x=>x.LicenseId)
        .Take(100).Select(x=>new{x.LicenseId,x.OrderItem.Product.Name}).ToListAsync()).Select(x=>new NamedChoice(x.LicenseId.ToString(),$"{x.Name} · License #{x.LicenseId}")).ToList();
}
