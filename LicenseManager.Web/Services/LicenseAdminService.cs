using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class LicenseAdminService(AppDbContext db, AuditService audit, TimeProvider clock, AuditReader reader)
{
    public async Task<AdminLicenseListViewModel> ListAsync(LicenseAdminQuery query)
    {
        DateTime now=clock.GetUtcNow().UtcDateTime;
        var rows=db.Licenses.AsNoTracking().Include(x=>x.OrderItem).ThenInclude(x=>x.Product).AsQueryable();
        if(!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>x.OrderItem.Product.Name.Contains(query.Q) || x.PlanName.Contains(query.Q));
        if(!string.IsNullOrWhiteSpace(query.ClientId)) rows=rows.Where(x=>x.OrderItem.Order.ClientId==query.ClientId);
        if(query.ProductId.HasValue) rows=rows.Where(x=>x.ProductId==query.ProductId);
        rows=query.Status switch
        {
            "active"=>rows.Where(x=>x.IsActive && (!x.ExpiresAtUtc.HasValue || x.ExpiresAtUtc>now)),
            "suspended"=>rows.Where(x=>!x.IsActive),
            "expired"=>rows.Where(x=>x.ExpiresAtUtc.HasValue && x.ExpiresAtUtc<=now),
            "limit"=>rows.Where(x=>x.DownloadCount>=x.DownloadLimit),
            _=>rows
        };
        var items=await rows.Include(x=>x.OrderItem.Order).OrderByDescending(x=>x.LicenseId).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new() {Query=query,Items=items.Take(query.PageSize).ToList(),HasNext=items.Count>query.PageSize,Products=await new NamedChoicesService(db).ProductsAsync(query.ProductId),Customers=await new NamedChoicesService(db).CustomersAsync(query.ClientId)};
    }
    public async Task<AdminLicenseDetailsViewModel?> GetAsync(int id, SearchQuery query)
    {
        var license=await db.Licenses.AsNoTracking().Include(x=>x.OrderItem).ThenInclude(x=>x.Order).Include(x=>x.OrderItem.Product).SingleOrDefaultAsync(x=>x.LicenseId==id);
        if(license is null) return null;
        var history=await reader.ListAsync(new AuditQuery {Q=id.ToString(),EntityType="License",Page=query.Page,PageSize=query.PageSize});
        return new() {License=license,History=history};
    }
    public async Task ChangeAsync(int id,string action,LicenseChangeForm form)
    {
        ValidateReason(form.Reason);
        await using var tx=await db.Database.BeginTransactionAsync();
        var license=await db.Licenses.SingleOrDefaultAsync(x=>x.LicenseId==id) ?? throw new BusinessException("License not found.");
        await ApplyAsync(license,action,form);
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task BulkAsync(BulkLicenseForm form)
    {
        ValidateReason(form.Reason);
        if(form.Ids.Length is <1 or >100 || form.Ids.Distinct().Count()!=form.Ids.Length || form.Ids.Any(x=>x<=0) || form.Action is not ("Suspend" or "Activate"))
            throw new BusinessException("Select 1–100 different licenses and a valid action.");
        await using var tx=await db.Database.BeginTransactionAsync();
        var licenses=await db.Licenses.Where(x=>form.Ids.Contains(x.LicenseId)).ToListAsync();
        if(licenses.Count!=form.Ids.Length) throw new BusinessException("Some licenses were not found. No changes were made.");
        foreach(var license in licenses) await ApplyAsync(license,form.Action,new() {Reason=form.Reason});
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task FillGrantAsync(GrantLicenseForm form)=>form.Products=await db.Products.AsNoTracking().OrderByDescending(x=>x.Id==form.ProductId).ThenBy(x=>x.Name).ThenBy(x=>x.Id).Take(100).ToListAsync();
    public async Task<int> GrantAsync(GrantLicenseForm form)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        int id = await GrantWithinTransactionAsync(form);
        await tx.CommitAsync(); return id;
    }
    public async Task<(Microsoft.AspNetCore.Identity.IdentityUser User, Product Product)> ResolveGrantAsync(string email, int productId)
    {
        string normalized = email.Trim().ToUpperInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.NormalizedEmail == normalized)
            ?? throw new BusinessException("Customer account not found. Register the account first.");
        if (!await new AccountAccess(db, clock).IsActiveAsync(user.Id)) throw new BusinessException("The customer account is blocked or unavailable.");
        var product = await db.Products.Include(x => x.DefaultLicensePlan).Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == productId) ?? throw new BusinessException("Product not found.");
        if (product.IsArchived || product.Category.IsArchived || product.DefaultLicensePlan.IsArchived)
            throw new BusinessException("The product, category or license plan is archived.");
        return (user, product);
    }
    public async Task<int> GrantWithinTransactionAsync(GrantLicenseForm form, int? limit = null, int? validityDays = null)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Grant requires a transaction.");
        ValidateReason(form.Reason);
        if (limit is < 0 or > 1000000 || validityDays is < 0 or > 3650) throw new BusinessException("Invalid grant overrides.");
        var resolved = await ResolveGrantAsync(form.ClientEmail, form.ProductId);
        var product = resolved.Product;
        var order = new Order(resolved.User.Id, OrderOrigin.AdminGrant);
        var item = new OrderItem(product.Id, 0m); item.Snapshot(product);
        if (limit.HasValue) item.DownloadLimit = limit.Value;
        if (validityDays.HasValue) item.ValidityDays = validityDays == 0 ? null : validityDays;
        order.AddItem(item); order.MarkAsPaid(); db.Orders.Add(order);
        await db.SaveChangesAsync();
        var license = new License(item, clock.GetUtcNow().UtcDateTime); db.Licenses.Add(license);
        await db.SaveChangesAsync();
        audit.Record("License.Granted", "License", license.LicenseId.ToString(), form.Reason, "",
            $"Order={order.OrderId}; Client={resolved.User.Id}; Product={product.Id}; Origin=AdminGrant; Price=0; " + Summary(license));
        audit.Record("Order.AdminGrant", "Order", order.OrderId.ToString(), form.Reason, "", $"Client={resolved.User.Id}; Product={product.Id}; Price=0; License={license.LicenseId}");
        await db.SaveChangesAsync(); return license.LicenseId;
    }
    private async Task ApplyAsync(License license,string action,LicenseChangeForm form,bool notify=true)
    {
        string before=Summary(license);
        switch(action)
        {
            case "Suspend":license.Suspend();break;
            case "Activate":license.Activate();break;
            case "Reset":license.ResetDownloads();break;
            case "Limit":
                if(form.DownloadLimit is null or <0 or >1000000) throw new BusinessException("Enter a limit between 0 and 1,000,000.");
                license.ChangeDownloadLimit(form.DownloadLimit.Value);break;
            case "Expiry":license.ChangeExpiry(form.ExpiresAtUtc.HasValue ? DateTime.SpecifyKind(form.ExpiresAtUtc.Value,DateTimeKind.Utc) : null);break;
            default:throw new BusinessException("Unknown license action.");
        }
        if (action == "Expiry") await ExpiryReminderService.SupersedeAsync(db, license.LicenseId, license.ExpiryVersion, clock.GetUtcNow().UtcDateTime);
        audit.Record("License."+action,"License",license.LicenseId.ToString(),form.Reason,before,Summary(license));
        if(!notify)return;
        var owner = await db.OrderItems.Where(x=>x.OrderItemId==license.OrderItemId).Select(x=>new {Client=x.Order.ClientId,Product=x.Product.Name}).SingleAsync();
        string title = action=="Reset" ? "Download counter reset" : action=="Suspend" ? "License suspended" : action=="Activate" ? "License activated" : "License updated";
        await new NotificationService(db,clock).QueueAsync(owner.Client,$"license:{license.LicenseId}:{license.Revision}",title,$"{owner.Product}: view your current license details.",$"/Licenses/Details/{license.LicenseId}");
    }
    // The caller owns the transaction: request decision and counter reset commit together.
    public async Task ResetWithinTransactionAsync(int id, string reason)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("A transaction is required.");
        ValidateReason(reason);
        var license = await db.Licenses.SingleOrDefaultAsync(x => x.LicenseId == id) ?? throw new BusinessException("License not found.");
        await ApplyAsync(license, "Reset", new LicenseChangeForm { Reason = reason },false);
    }
    private static void ValidateReason(string reason)
    {
        if(string.IsNullOrWhiteSpace(reason) || reason.Length>500) throw new BusinessException("Enter a reason (up to 500 characters).");
    }
    private static string Summary(License x)=>$"Active={x.IsActive}; Count={x.DownloadCount}; Limit={x.DownloadLimit}; ExpiresUtc={x.ExpiresAtUtc:O}; Plan={x.PlanName}";
}
