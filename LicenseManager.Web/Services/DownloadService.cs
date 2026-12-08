using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LicenseManager.Web.Services;

public record TicketIssue(string? Token, DownloadResult? Failure);
public record DownloadTransfer(DownloadResult Result, Stream? Stream = null, string? FileName = null);

public class DownloadService(AppDbContext db, IFileStorage storage, TimeProvider clock, ILogger<DownloadService> logger)
{
    public Task<TicketIssue> IssueAsync(string client,int licenseId,int? releaseId,string? ip) =>
        GuardAsync(client,()=>IssueOnceAsync(client,licenseId,releaseId,ip),()=>new TicketIssue(null,DownloadResult.Busy),ip);

    private async Task<TicketIssue> IssueOnceAsync(string client,int licenseId,int? releaseId,string? ip)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        DateTime now=clock.GetUtcNow().UtcDateTime;
        if (!await new AccountAccess(db, clock).IsActiveAsync(client)) { await RejectAsync(tx,client,null,null,ip,DownloadResult.AccountUnavailable); return new(null,DownloadResult.AccountUnavailable); }
        var license=await OwnedLicense(client,licenseId).SingleOrDefaultAsync();
        if(license is null) { await RejectAsync(tx,client,null,null,ip,DownloadResult.InvalidLicense);return new(null,DownloadResult.InvalidLicense); }
        var failure=DownloadEligibility.Check(license,now);
        if(failure.HasValue) {await RejectAsync(tx,client,licenseId,null,ip,failure.Value);return new(null,failure);}
        var release=await db.ProductReleases.AsNoTracking()
            .Where(x=>(!releaseId.HasValue || x.Id==releaseId) && x.ProductId==license.ProductId && x.Status==ReleaseStatus.Published)
            .OrderByDescending(x=>x.Id).FirstOrDefaultAsync();
        if(release is null) {await RejectAsync(tx,client,licenseId,null,ip,DownloadResult.ReleaseUnavailable);return new(null,DownloadResult.ReleaseUnavailable);}
        string token=WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        db.DownloadTickets.Add(new DownloadTicket {TokenHash=Hash(token),ClientId=client,LicenseId=licenseId,ProductReleaseId=release.Id,CreatedAtUtc=now,ExpiresAtUtc=now.AddSeconds(60)});
        await db.SaveChangesAsync();await tx.CommitAsync();return new(token,null);
    }

    public Task<DownloadTransfer> ConsumeAsync(string client,string token,string? ip) =>
        GuardAsync(client,()=>ConsumeOnceAsync(client,token,ip),()=>new DownloadTransfer(DownloadResult.Busy),ip);

    private async Task<DownloadTransfer> ConsumeOnceAsync(string client,string token,string? ip)
    {
        Stream? stream=null;
        bool handedOff=false;
        try
        {
            // SQLite pradeda rašymo transakciją prieš skaitymą. Sprendimo nelaiko proceso atminties užraktas.
            await using var tx=await db.Database.BeginTransactionAsync();
            DateTime now=clock.GetUtcNow().UtcDateTime;
            if (!await new AccountAccess(db, clock).IsActiveAsync(client)) return await RejectAsync(tx,client,null,null,ip,DownloadResult.AccountUnavailable);
            string hash=ValidToken(token) ? Hash(token) : "";
            var ticket=await db.DownloadTickets.AsNoTracking().Include(x=>x.ProductRelease)
                .Include(x=>x.License).ThenInclude(x=>x.OrderItem).ThenInclude(x=>x.Order)
                .SingleOrDefaultAsync(x=>x.TokenHash==hash && x.ClientId==client);
            if(ticket is null || ticket.License.OrderItem.Order.ClientId!=client)
                return await RejectAsync(tx,client,null,null,ip,DownloadResult.InvalidTicket);
            if(ticket.ConsumedAtUtc.HasValue || ticket.ExpiresAtUtc<=now)
                return await RejectAsync(tx,client,ticket.LicenseId,ticket.ProductReleaseId,ip,DownloadResult.InvalidTicket);
            var failure=DownloadEligibility.Check(ticket.License,now);
            if(failure.HasValue) return await RejectAsync(tx,client,ticket.LicenseId,ticket.ProductReleaseId,ip,failure.Value);
            var release=ticket.ProductRelease;
            if(release.Status!=ReleaseStatus.Published || release.ProductId!=ticket.License.ProductId)
                return await RejectAsync(tx,client,ticket.LicenseId,null,ip,DownloadResult.ReleaseUnavailable);
            try {stream=storage.TryOpen(release.StorageKey);}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException) {stream=null;}
            if(stream is null || stream.Length!=release.SizeBytes)
                return await RejectAsync(tx,client,ticket.LicenseId,release.Id,ip,DownloadResult.MissingFile);

            int quota=await db.Licenses.Where(x=>x.LicenseId==ticket.LicenseId && x.IsActive && x.DownloadCount<x.DownloadLimit &&
                (!x.ExpiresAtUtc.HasValue || x.ExpiresAtUtc>now) && x.OrderItem.Order.ClientId==client && x.OrderItem.Order.PaymentStatus==OrderPaymentStatus.Paid)
                .ExecuteUpdateAsync(set=>set.SetProperty(x=>x.DownloadCount,x=>x.DownloadCount+1).SetProperty(x=>x.Revision,Guid.NewGuid().ToString("N")));
            int consumed=quota==1 ? await db.DownloadTickets.Where(x=>x.Id==ticket.Id && x.ClientId==client && x.ConsumedAtUtc==null && x.ExpiresAtUtc>now)
                .ExecuteUpdateAsync(set=>set.SetProperty(x=>x.ConsumedAtUtc,(DateTime?)now)) : 0;
            if(quota!=1 || consumed!=1)
            {
                await tx.RollbackAsync();
                // Po rollback jokios kvotos / bilieto dalies nepaliekame. Klientas gali saugiai kartoti.
                throw new DownloadConflictException();
            }
            AddAttempt(client,ticket.LicenseId,release.Id,ip,DownloadResult.TransferStarted,now);
            await db.SaveChangesAsync();await tx.CommitAsync();
            handedOff=true;return new(DownloadResult.TransferStarted,stream,release.OriginalFileName);
        }
        finally {if(!handedOff && stream is not null) await stream.DisposeAsync();}
    }

    private IQueryable<License> OwnedLicense(string client,int id)=>db.Licenses.AsNoTracking().Include(x=>x.OrderItem).ThenInclude(x=>x.Order)
        .Where(x=>x.LicenseId==id && x.OrderItem.Order.ClientId==client);
    private async Task<DownloadTransfer> RejectAsync(IDbContextTransaction tx,string client,int? license,int? release,string? ip,DownloadResult result)
    {
        AddAttempt(client,license,release,ip,result,clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync();await tx.CommitAsync();return new(result);
    }
    private void AddAttempt(string client,int? license,int? release,string? ip,DownloadResult result,DateTime now)=>
        db.DownloadAttempts.Add(new DownloadAttempt {ClientId=client,LicenseId=license,ProductReleaseId=release,CreatedAtUtc=now,RemoteIpAddress=ip,Result=result});

    private async Task<T> GuardAsync<T>(string client,Func<Task<T>> action,Func<T> busy,string? ip)
    {
        if(string.IsNullOrWhiteSpace(client)) throw new ArgumentException("A customer is required.",nameof(client));
        for(int attempt=0;attempt<3;attempt++)
        {
            try {return await action();}
            catch(Exception ex) when(ex is DownloadConflictException || ex is SqliteException {SqliteErrorCode:5 or 6} || ex is DbUpdateException {InnerException:SqliteException {SqliteErrorCode:5 or 6}})
            {
                db.ChangeTracker.Clear();
                if(attempt<2) await Task.Delay(50*(attempt+1));
            }
        }
        try {AddAttempt(client,null,null,ip,DownloadResult.Busy,clock.GetUtcNow().UtcDateTime);await db.SaveChangesAsync();}
        catch(Exception ex) when(ex is SqliteException {SqliteErrorCode:5 or 6} || ex is DbUpdateException {InnerException:SqliteException {SqliteErrorCode:5 or 6}})
        { db.ChangeTracker.Clear();logger.LogWarning("SQLite užrakinta; užklausos Busy istorijos įrašyti nepavyko. Bilietai ir raktai nefiksuojami."); }
        return busy();
    }
    public async Task<DownloadHistoryViewModel> HistoryAsync(string client,DownloadQuery query,bool admin=false)
    {
        var rows=db.DownloadAttempts.AsNoTracking().Include(x=>x.License).ThenInclude(x=>x!.OrderItem).ThenInclude(x=>x.Product).Include(x=>x.ProductRelease).AsQueryable();
        if(!admin) rows=rows.Where(x=>x.ClientId==client);
        else if(!string.IsNullOrWhiteSpace(query.ClientId)) rows=rows.Where(x=>x.ClientId==query.ClientId);
        if(query.LicenseId.HasValue) rows=rows.Where(x=>x.LicenseId==query.LicenseId);
        if(query.Result.HasValue) rows=rows.Where(x=>x.Result==query.Result);
        if(!string.IsNullOrWhiteSpace(query.Q)) rows=rows.Where(x=>x.License!=null && x.License.OrderItem.Product.Name.Contains(query.Q));
        var items=await rows.OrderByDescending(x=>x.Id).Skip((query.Page-1)*query.PageSize).Take(query.PageSize+1).ToListAsync();
        return new() {Query=query,Items=items.Take(query.PageSize).ToList(),HasNext=items.Count>query.PageSize,IsAdmin=admin,Licenses=await new NamedChoicesService(db).LicensesAsync(client,admin,query.LicenseId),Customers=admin?await new NamedChoicesService(db).CustomersAsync(query.ClientId):new()};
    }
    private static bool ValidToken(string token)=>token.Length==43 && Regex.IsMatch(token,"^[A-Za-z0-9_-]+$");
    private static string Hash(string token)=>Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    private sealed class DownloadConflictException : Exception;
}
