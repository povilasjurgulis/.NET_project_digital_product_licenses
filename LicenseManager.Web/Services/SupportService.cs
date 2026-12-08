using LicenseManager.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class SupportService(AppDbContext db, LicenseAdminService licenses, AuditService audit, TimeProvider clock)
{
    public async Task<SupportList> ListAsync(string client, SupportQuery query, bool admin = false)
    {
        var rows=db.Set<SupportTicket>().AsNoTracking();
        if (!admin) rows=rows.Where(x=>x.ClientId==client);
        else if (!string.IsNullOrWhiteSpace(query.ClientId)) rows=rows.Where(x=>x.ClientId==query.ClientId);
        if (!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>x.Subject.Contains(query.Q));
        if (query.Status.HasValue) rows=rows.Where(x=>x.Status==query.Status);
        if (query.Kind.HasValue) rows=rows.Where(x=>x.Kind==query.Kind);
        var items=await rows.OrderByDescending(x=>x.UpdatedAtUtc).ThenByDescending(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new(items.Take(query.PageSize).ToList(),query,items.Count>query.PageSize,admin) { UnreadIds=admin?await new AdminActivityService(db,clock).SupportIdsAsync(client,items.Select(x=>x.Id).ToArray()):new() };
    }
    public async Task<SupportConversation?> DetailsAsync(string client,int id,SearchQuery query,bool admin=false)
    {
        var ticket=await db.Set<SupportTicket>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id && (admin || x.ClientId==client));
        if (ticket is null) return null;
        var messages=await db.Set<SupportMessage>().AsNoTracking().Where(x=>x.SupportTicketId==id).OrderByDescending(x=>x.Id)
            .Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        var license=ticket.LicenseId.HasValue?await db.Licenses.AsNoTracking().Include(x=>x.OrderItem.Product).SingleOrDefaultAsync(x=>x.LicenseId==ticket.LicenseId):null;
        string email=admin?await db.Users.Where(x=>x.Id==ticket.ClientId).Select(x=>x.Email??"").SingleAsync():"";
        string request=await db.Set<SupportMessage>().Where(x=>x.SupportTicketId==id && !x.IsAdmin).OrderBy(x=>x.Id).Select(x=>x.Text).FirstOrDefaultAsync()??"";
        return new(ticket,messages.Take(query.PageSize).Reverse().ToList(),query,messages.Count>query.PageSize,admin)
        {Context=new(license?.OrderItem.Product.Name??"General support",email,ticket.LicenseId,license?.DownloadCount??0,license?.DownloadLimit??0,request)};
    }
    public async Task FillFormAsync(string client,SupportForm form)
    {
        form.LicenseChoices=(await new PurchaseService(db,clock).GetLicensesAsync(client,null,null,1)).Items.ToList();
        if(form.LicenseId.HasValue)
        {
            var owned=await new PurchaseService(db,clock).GetLicenseAsync(client,form.LicenseId.Value) ?? throw new BusinessException("License unavailable.");
            if(!form.LicenseChoices.Any(x=>x.LicenseId==owned.LicenseId))form.LicenseChoices.Add(owned);
            if(form.Kind==SupportKind.DownloadReset)form.Subject=$"Download reset — {owned.ProductName}";
        }
    }
    public Task<int?> PendingResetAsync(string client,int license)=>db.Set<SupportTicket>().Where(x=>x.ClientId==client && x.LicenseId==license && x.Kind==SupportKind.DownloadReset && x.Decision==ResetDecision.Pending).Select(x=>(int?)x.Id).SingleOrDefaultAsync();
    public async Task<int> CreateAsync(string client,SupportForm form)
    {
        Validate(form);
        await using var tx=await db.Database.BeginTransactionAsync();
        if (!await new AccountAccess(db,clock).IsActiveAsync(client)) throw new BusinessException("Your account is unavailable.");
        if (form.Kind==SupportKind.DownloadReset && !form.LicenseId.HasValue) throw new BusinessException("Choose a license for the reset request.");
        if (form.LicenseId.HasValue)
        {
            var license=await db.Licenses.AsNoTracking().SingleOrDefaultAsync(x=>x.LicenseId==form.LicenseId && x.OrderItem.Order.ClientId==client && x.OrderItem.Order.PaymentStatus==OrderPaymentStatus.Paid)
                ?? throw new BusinessException("License unavailable.");
            if (form.Kind==SupportKind.DownloadReset)
            {
                if (!license.IsActive || license.ExpiresAtUtc<=clock.GetUtcNow().UtcDateTime || license.DownloadLimit<=0 || license.DownloadCount<license.DownloadLimit)
                    throw new BusinessException("Reset requests require an active, unexpired license with its download limit reached.");
                if (await db.Set<SupportTicket>().AnyAsync(x=>x.LicenseId==form.LicenseId && x.Kind==SupportKind.DownloadReset && x.Decision==ResetDecision.Pending))
                    throw new BusinessException("A reset request is already awaiting a decision for this license.");
            }
        }
        DateTime now=clock.GetUtcNow().UtcDateTime;
        var ticket=new SupportTicket {ClientId=client,Subject=form.Subject.Trim(),Kind=form.Kind,LicenseId=form.LicenseId,CreatedAtUtc=now,UpdatedAtUtc=now};
        db.Add(ticket); await db.SaveChangesAsync();
        var initial=new SupportMessage {SupportTicketId=ticket.Id,AuthorId=client,Text=form.Text.Trim(),CreatedAtUtc=now};db.Add(initial);
        await db.SaveChangesAsync();ticket.CustomerActivityVersion=initial.Id;await db.SaveChangesAsync(); await tx.CommitAsync(); return ticket.Id;
    }
    public async Task ReplyAsync(string actor,int id,SupportReply reply,bool admin=false)
    {
        Validate(reply);
        await using var tx=await db.Database.BeginTransactionAsync();
        var ticket=await Owned(actor,id,admin);
        if (ticket.Status==SupportStatus.Closed) throw new BusinessException("This conversation is closed.");
        var message=new SupportMessage {SupportTicketId=id,AuthorId=actor,IsAdmin=admin,Text=reply.Text.Trim(),CreatedAtUtc=clock.GetUtcNow().UtcDateTime};
        db.Add(message); ticket.Status=admin?SupportStatus.WaitingForCustomer:SupportStatus.Open; Touch(ticket);
        if (admin) audit.Record("Support.Reply","SupportTicket",id.ToString(),"Support reply","",$"Client={ticket.ClientId}; Status={ticket.Status}");
        await db.SaveChangesAsync(); // Allocate message ID inside the same transaction.
        if(!admin)ticket.CustomerActivityVersion=message.Id;
        if (admin) await new NotificationService(db,clock).QueueAsync(ticket.ClientId,$"support-reply:{message.Id}","Support replied",ticket.Subject,$"/support/{id}");
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task CloseAsync(string client,int id)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        var ticket=await Owned(client,id,false);
        if (ticket.Status==SupportStatus.Closed) return;
        ticket.Status=SupportStatus.Closed;
        if (ticket.Kind==SupportKind.DownloadReset && ticket.Decision==ResetDecision.Pending)
        { ticket.Decision=ResetDecision.Rejected; ticket.DecisionReason="Request closed by customer."; ticket.DecisionMessage="You closed this download reset request."; ticket.DecidedBy=client; ticket.DecidedAtUtc=clock.GetUtcNow().UtcDateTime; }
        Touch(ticket); await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task ChangeAsync(string actor,int id,string action,SupportDecisionForm form)
    {
        Validate(form);
        await using var tx=await db.Database.BeginTransactionAsync();
        var ticket=await Owned(actor,id,true); string before=$"Status={ticket.Status}; Decision={ticket.Decision}";
        if (action is "Approve" or "Reject")
        {
            if (ticket.Kind!=SupportKind.DownloadReset) throw new BusinessException("This is not a download reset request.");
            if (ticket.Decision!=ResetDecision.Pending) return; // A decided request never resets again.
            if (ticket.Status==SupportStatus.Closed) throw new BusinessException("This request is closed.");
            if (action=="Approve") await licenses.ResetWithinTransactionAsync(ticket.LicenseId!.Value,form.Reason);
            ticket.Decision=action=="Approve"?ResetDecision.Approved:ResetDecision.Rejected;
            if(action=="Reject" && string.IsNullOrWhiteSpace(form.CustomerMessage))throw new BusinessException("Provide an explanation for the customer. Internal audit reasons are not shared.");
            ticket.DecisionMessage=string.IsNullOrWhiteSpace(form.CustomerMessage)?"Your download counter has been reset. You can return to My Library.":form.CustomerMessage.Trim();
            ticket.DecisionReason=form.Reason.Trim(); ticket.DecidedBy=actor; ticket.DecidedAtUtc=clock.GetUtcNow().UtcDateTime;
            ticket.Status=SupportStatus.Resolved;
        }
        else if (action=="Status")
        {
            if (ticket.Status==SupportStatus.Closed) throw new BusinessException("Closed conversations cannot be reopened.");
            if (ticket.Kind==SupportKind.DownloadReset && ticket.Decision==ResetDecision.Pending && form.Status is SupportStatus.Resolved or SupportStatus.Closed)
                throw new BusinessException("Approve or reject this reset request before closing it.");
            ticket.Status=form.Status;
        }
        else throw new BusinessException("Unknown support action.");
        Touch(ticket); audit.Record("Support."+action,"SupportTicket",id.ToString(),form.Reason,before,$"Status={ticket.Status}; Decision={ticket.Decision}");
        if(action is "Approve" or "Reject")
        {
            string product=await db.Licenses.Where(x=>x.LicenseId==ticket.LicenseId).Select(x=>x.OrderItem.Product.Name).SingleAsync();
            string outcome=action=="Approve"?"approved":"declined";
            await new NotificationService(db,clock).QueueAsync(ticket.ClientId,$"support-decision:{id}",$"Download reset {outcome}",$"{product}: your download reset request was {outcome}.",$"/support/{id}");
        }
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    private async Task<SupportTicket> Owned(string client,int id,bool admin) =>
        await db.Set<SupportTicket>().SingleOrDefaultAsync(x=>x.Id==id && (admin || x.ClientId==client)) ?? throw new BusinessException("Conversation unavailable.");
    private void Touch(SupportTicket ticket) {ticket.UpdatedAtUtc=clock.GetUtcNow().UtcDateTime;ticket.Revision=Guid.NewGuid().ToString("N");}
    private static void Validate(object form)
    {
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(form,new(form),null,true)) throw new BusinessException("Complete the required fields within the displayed limits.");
        if (form is SupportReply r && string.IsNullOrWhiteSpace(r.Text) || form is SupportForm f && (string.IsNullOrWhiteSpace(f.Subject) || string.IsNullOrWhiteSpace(f.Text)))
            throw new BusinessException("Enter a subject and message.");
    }
}
