using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace LicenseManager.Web.Services;

public class ApiKeyForm
{
    [Required, StringLength(80)] public string Name { get; set; } = "";
    [Range(1,365)] public int ValidDays { get; set; } = 90;
    public string[] Scopes { get; set; } = [];
}
public class ApiKeyQuery : LicenseManager.Web.ViewModels.SearchQuery
{
    [RegularExpression("^(all|active|expired|revoked)$")] public string Status {get;set;}="all";
}
public record ApiKeyCreated(ApiKey Metadata, string Secret);
public class ApiKeyService(AppDbContext db, AccountAccess accounts, TimeProvider clock)
{
    public static readonly string[] AllowedScopes = ["licenses:read", "licenses:validate", "orders:read"];
    public static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
    public async Task<List<ApiKey>> ListAsync(string owner, ApiKeyQuery query)
    {
        var rows=db.Set<ApiKey>().AsNoTracking().Where(x=>x.OwnerId==owner);
        if(!string.IsNullOrWhiteSpace(query.Q))rows=rows.Where(x=>x.Name.Contains(query.Q));
        DateTime now=clock.GetUtcNow().UtcDateTime;
        rows=query.Status switch {
            "active"=>rows.Where(x=>x.RevokedAtUtc==null && x.ExpiresAtUtc>now),
            "expired"=>rows.Where(x=>x.RevokedAtUtc==null && x.ExpiresAtUtc<=now),
            "revoked"=>rows.Where(x=>x.RevokedAtUtc!=null), _=>rows
        };
        return await rows.OrderByDescending(x=>x.Id).Skip((Math.Clamp(query.Page,1,10000)-1)*20).Take(21).ToListAsync();
    }
    public async Task<ApiKeyCreated> CreateAsync(string owner, ApiKeyForm form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new(form), errors, true)) throw new BusinessException(errors[0].ErrorMessage!);
        if (!await accounts.IsActiveAsync(owner)) throw new BusinessException("Your account is unavailable.");
        if (form.Scopes.Length == 0 || form.Scopes.Any(x => !AllowedScopes.Contains(x))) throw new BusinessException("Select at least one valid permission.");
        if (await db.Set<ApiKey>().CountAsync(x => x.OwnerId == owner && x.RevokedAtUtc == null && x.ExpiresAtUtc > clock.GetUtcNow().UtcDateTime) >= 20)
            throw new BusinessException("Revoke an existing key before creating another (20 active keys maximum).");
        string secret = "cvk_" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var key = new ApiKey { OwnerId=owner, Name=form.Name.Trim(), Prefix=secret[..12], SecretHash=Hash(secret),
            Scopes=string.Join(' ', form.Scopes.Distinct().Order()), CreatedAtUtc=clock.GetUtcNow().UtcDateTime,
            ExpiresAtUtc=clock.GetUtcNow().UtcDateTime.AddDays(form.ValidDays) };
        db.Add(key); await db.SaveChangesAsync();
        return new(key,secret);
    }
    public async Task<bool> RevokeAsync(string owner,int id)
    {
        var key=await db.Set<ApiKey>().SingleOrDefaultAsync(x=>x.Id==id && x.OwnerId==owner);
        if(key is null) return false;
        key.RevokedAtUtc ??= clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(); return true;
    }
    public async Task<ApiKey?> AuthenticateAsync(string secret)
    {
        if(secret.Length != 68 || !secret.StartsWith("cvk_",StringComparison.Ordinal)) return null;
        string hash=Hash(secret); DateTime now=clock.GetUtcNow().UtcDateTime;
        var key=await db.Set<ApiKey>().AsNoTracking().SingleOrDefaultAsync(x=>x.SecretHash==hash && x.RevokedAtUtc==null && x.ExpiresAtUtc>now);
        if(key is null || !await accounts.IsActiveAsync(key.OwnerId)) return null;
        await db.Set<ApiKey>().Where(x=>x.Id==key.Id && x.RevokedAtUtc==null).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.LastUsedAtUtc,now));
        return key;
    }
}
