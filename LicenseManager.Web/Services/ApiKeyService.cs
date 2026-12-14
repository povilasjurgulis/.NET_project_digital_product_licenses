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
public class ApiKeyRotationForm
{
    [Required, StringLength(80)] public string Name { get; set; } = "";
    public string[] Scopes { get; set; } = [];
    [Range(0,60)] public int OverlapMinutes { get; set; }
}
public record ApiKeyRotationPage(ApiKey Key, ApiKeyRotationForm Form);
public class ApiKeyService(AppDbContext db, AccountAccess accounts, TimeProvider clock, AuditService audit)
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
        await using var tx = await db.Database.BeginTransactionAsync();
        var created = Stage(owner, form.Name, form.Scopes, clock.GetUtcNow().UtcDateTime.AddDays(form.ValidDays));
        await db.SaveChangesAsync();
        Lifecycle("Created", created.Metadata, "API key created");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return created;
    }
    private ApiKeyCreated Stage(string owner, string name, IEnumerable<string> scopes, DateTime expiry)
    {
        string secret = "cvk_" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));
        var key = new ApiKey {
            OwnerId = owner, Name = name.Trim(), Prefix = secret[..12], SecretHash = Hash(secret),
            Scopes = string.Join(' ', scopes.Distinct().Order()), CreatedAtUtc = clock.GetUtcNow().UtcDateTime, ExpiresAtUtc = expiry
        };
        db.Add(key); return new(key, secret);
    }
    private void Lifecycle(string action, ApiKey key, string reason) => audit.Record("ApiKey." + action, "ApiKey", key.Id.ToString(), reason, "",
        $"Prefix={key.Prefix}; Scopes={key.Scopes}; ExpiresUtc={key.ExpiresAtUtc:O}; Replaces={key.ReplacesKeyId}; RetiresUtc={key.RetiresAtUtc:O}", systemActor: key.OwnerId);
    public async Task<bool> RevokeAsync(string owner, int id)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var key = await db.Set<ApiKey>().SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == owner);
        if (key is null) return false;
        if (key.RevokedAtUtc is null)
        {
            key.RevokedAtUtc = clock.GetUtcNow().UtcDateTime;
            Lifecycle("Revoked", key, "Owner revoked API key");
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync(); return true;
    }
    public async Task<ApiKey?> RotationKeyAsync(string owner, int id)
    {
        DateTime now = clock.GetUtcNow().UtcDateTime;
        if (!await accounts.IsActiveAsync(owner)) return null;
        return await db.Set<ApiKey>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == owner && x.RevokedAtUtc == null && x.ExpiresAtUtc > now && x.RetiresAtUtc == null);
    }
    public async Task<ApiKeyCreated> RotateAsync(string owner, int id, ApiKeyRotationForm form)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(form, new(form), errors, true)) throw new BusinessException(errors[0].ErrorMessage!);
        if (form.OverlapMinutes is not (0 or 15 or 60)) throw new BusinessException("Choose immediate replacement, 15 minutes or 60 minutes.");
        await using var tx = await db.Database.BeginTransactionAsync();
        db.ChangeTracker.Clear();
        if (!await accounts.IsActiveAsync(owner)) throw new BusinessException("Your account is unavailable.");
        var old = await db.Set<ApiKey>().SingleOrDefaultAsync(x => x.Id == id && x.OwnerId == owner) ?? throw new BusinessException("API key unavailable.");
        DateTime now = clock.GetUtcNow().UtcDateTime;
        if (old.RevokedAtUtc.HasValue || old.ExpiresAtUtc <= now || old.RetiresAtUtc.HasValue || await db.Set<ApiKey>().AnyAsync(x => x.ReplacesKeyId == id))
            throw new BusinessException("This key is expired, revoked or already rotated. Open API keys to check the current state.");
        string[] allowed = old.Scopes.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (form.Scopes.Length == 0 || form.Scopes.Any(x => !allowed.Contains(x))) throw new BusinessException("Keep or reduce the existing permissions. New permissions cannot be added by rotation.");
        int active = await db.Set<ApiKey>().CountAsync(x => x.OwnerId == owner && x.RevokedAtUtc == null && x.ExpiresAtUtc > now);
        if (form.OverlapMinutes > 0 && active >= 20) throw new BusinessException("There are already 20 active keys. Choose immediate replacement or revoke another key.");
        DateTime replacementExpiry = old.ExpiresAtUtc;
        old.RetiresAtUtc = form.OverlapMinutes == 0 ? now : now.AddMinutes(form.OverlapMinutes) < old.ExpiresAtUtc ? now.AddMinutes(form.OverlapMinutes) : old.ExpiresAtUtc;
        if (form.OverlapMinutes == 0) old.RevokedAtUtc = now;
        else old.ExpiresAtUtc = old.RetiresAtUtc.Value;
        var replacement = Stage(owner, form.Name, form.Scopes, replacementExpiry);
        replacement.Metadata.ReplacesKeyId = old.Id;
        await db.SaveChangesAsync();
        Lifecycle("Rotated", replacement.Metadata, $"Owner rotated API key; overlap={form.OverlapMinutes} minutes");
        Lifecycle("Retiring", old, "Old key retired through owner rotation");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return replacement;
    }
    public async Task<int> RevokeAllAsync(string owner, bool confirmed)
    {
        if (!confirmed) throw new BusinessException("Confirm that all your API keys should be revoked.");
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await accounts.IsActiveAsync(owner)) throw new BusinessException("Your account is unavailable.");
        DateTime now = clock.GetUtcNow().UtcDateTime;
        int count = await db.Set<ApiKey>().Where(x => x.OwnerId == owner && x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAtUtc, now));
        audit.Record("ApiKey.RevokedAll", "User", owner, "Owner confirmed revocation of all API keys", "", $"Revoked={count}", systemActor: owner);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return count;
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
