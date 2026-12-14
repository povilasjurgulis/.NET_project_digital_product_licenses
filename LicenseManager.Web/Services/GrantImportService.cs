using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LicenseManager.Web.ViewModels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic.FileIO;

namespace LicenseManager.Web.Services;

public record GrantImportConfirmation(string Batch, string Administrator, DateTime UntilUtc);
public class GrantImportService(AppDbContext db, LicenseAdminService grants, AuditService audit, TimeProvider clock, IDataProtectionProvider protection)
{
    private readonly IDataProtector confirm = protection.CreateProtector("CreatorVault.GrantImport.v1");
    public const int MaximumBytes = 1024 * 1024;
    public static string Sample => "customer_email,product_id,download_limit,validity_days\r\ncustomer@example.test,1,,\r\n";
    public static List<GrantImportRow> Parse(string csv)
    {
        using var parser = new TextFieldParser(new StringReader(csv)) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = true };
        parser.SetDelimiters(",");
        try
        {
            var header = parser.ReadFields();
            if (header is null || !header.Select(x => x.TrimStart('\uFEFF').ToLowerInvariant()).SequenceEqual(new[] { "customer_email", "product_id", "download_limit", "validity_days" }))
                throw new BusinessException("Use the four documented columns in the sample CSV, in the same order.");
            var rows = new List<GrantImportRow>();
            var distinct = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (!parser.EndOfData)
            {
                int number = checked((int)parser.LineNumber);
                var fields = parser.ReadFields(); if (fields is null) break;
                if (rows.Count == 100) throw new BusinessException("Upload at most 100 data rows. No licenses were created.");
                var row = new GrantImportRow { RowNumber = number };
                if (fields.Length != 4) row.Error = "Expected exactly four columns.";
                else
                {
                    row.CustomerEmail = fields[0];
                    if (fields[0].Length > 256 || !new EmailAddressAttribute().IsValid(fields[0])) row.Error = "Enter a valid registered customer email.";
                    if (!int.TryParse(fields[1], out int product) || product <= 0) row.Error = "Product ID must be a positive integer.";
                    row.ProductId = product;
                    row.LimitOverride = Optional(fields[2], 1000000, "download_limit", row);
                    row.ValidityOverride = Optional(fields[3], 3650, "validity_days", row);
                    if (!distinct.Add(fields[0].ToUpperInvariant() + ":" + product)) row.Error = "Duplicate customer/product row. Keep only one.";
                }
                rows.Add(row);
            }
            if (rows.Count == 0) throw new BusinessException("The CSV contains no data rows.");
            return rows;
        }
        catch (MalformedLineException) { throw new BusinessException($"Malformed quoted CSV near line {parser.ErrorLineNumber}. No licenses were created."); }
    }
    private static int? Optional(string text, int maximum, string column, GrantImportRow row)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (int.TryParse(text, out int value) && value >= 0 && value <= maximum) return value;
        row.Error = $"{column} must be blank or an integer from 0 to {maximum}."; return null;
    }
    private static string Fingerprint(string user, Product product) => Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new {
        user, product.Id, product.Name, product.DefaultLicensePlanId, PlanName=product.DefaultLicensePlan.Name,
        product.DefaultLicensePlan.DownloadLimit, product.DefaultLicensePlan.ValidityDays
    })));
    private Task<bool> OwnsAsync(string owner, int product) => db.Licenses.AnyAsync(x => x.ProductId == product && x.OrderItem.Order.ClientId == owner && x.OrderItem.Order.PaymentStatus == OrderPaymentStatus.Paid);
    public async Task<string> PreviewAsync(string administrator, GrantImportUpload form)
    {
        if (form.File is null || form.File.Length is <= 0 or > MaximumBytes) throw new BusinessException("Upload a UTF-8 CSV of up to 1 MB.");
        if (string.IsNullOrWhiteSpace(form.Reason) || form.Reason.Length > 400) throw new BusinessException("Enter an administrative reason of up to 400 characters.");
        using var output = new MemoryStream(); await using var source = form.File.OpenReadStream();
        byte[] buffer = new byte[8192]; int read;
        while ((read = await source.ReadAsync(buffer)) > 0)
        {
            if (output.Length + read > MaximumBytes) throw new BusinessException("The CSV exceeds 1 MB.");
            await output.WriteAsync(buffer.AsMemory(0, read));
        }
        string text;
        try { text = new UTF8Encoding(false, true).GetString(output.ToArray()); }
        catch (DecoderFallbackException) { throw new BusinessException("Save the CSV as UTF-8 before uploading."); }
        var rows = Parse(text);
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var row in rows.Where(x => x.Error is null))
        {
            try
            {
                var result = await grants.ResolveGrantAsync(row.CustomerEmail, row.ProductId);
                row.ClientId = result.User.Id; row.CustomerEmail = result.User.Email!; row.ProductName = result.Product.Name;
                row.PlanName = result.Product.DefaultLicensePlan.Name; row.TermsFingerprint = Fingerprint(result.User.Id, result.Product);
                row.EffectiveLimit = row.LimitOverride ?? result.Product.DefaultLicensePlan.DownloadLimit;
                row.EffectiveValidityDays = row.ValidityOverride.HasValue ? row.ValidityOverride == 0 ? null : row.ValidityOverride : result.Product.DefaultLicensePlan.ValidityDays;
                row.ExistingOwnership = await OwnsAsync(row.ClientId, row.ProductId);
            }
            catch (BusinessException ex) { row.Error = ex.Message; }
        }
        DateTime now = clock.GetUtcNow().UtcDateTime;
        var batch = new GrantImportBatch { Id = Guid.NewGuid().ToString("N"), AdministratorId = administrator,
            CreatedAtUtc = now, ExpiresAtUtc = now.AddMinutes(30), Reason = form.Reason.Trim(), RowCount = rows.Count, ErrorCount = rows.Count(x => x.Error is not null) };
        db.Add(batch);
        foreach (var row in rows) { row.GrantImportBatchId = batch.Id; db.Add(row); }
        audit.Record("GrantImport.Previewed", "GrantImportBatch", batch.Id, form.Reason, "", $"Rows={batch.RowCount}; Errors={batch.ErrorCount}");
        await db.SaveChangesAsync(); await tx.CommitAsync(); return batch.Id;
    }
    public async Task<GrantImportDetails?> DetailsAsync(string administrator, string id, int page)
    {
        var batch = await db.Set<GrantImportBatch>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.AdministratorId == administrator);
        if (batch is null) return null;
        var rows = await db.Set<GrantImportRow>().AsNoTracking().Where(x => x.GrantImportBatchId == id)
            .OrderBy(x => x.RowNumber).Skip((page - 1) * 20).Take(21).ToListAsync();
        return new(batch, rows.Take(20).ToList(), page, rows.Count > 20, confirm.Protect(JsonSerializer.Serialize(new GrantImportConfirmation(id, administrator, batch.ExpiresAtUtc))));
    }
    public async Task ConfirmAsync(string administrator, string id, string token, bool allowExisting)
    {
        GrantImportConfirmation accepted;
        try { accepted = JsonSerializer.Deserialize<GrantImportConfirmation>(confirm.Unprotect(token)) ?? throw new CryptographicException(); }
        catch (Exception ex) when (ex is CryptographicException or JsonException or ArgumentException) { throw new BusinessException("Invalid confirmation. Open your validated preview again."); }
        if (accepted.Administrator != administrator || accepted.Batch != id) throw new BusinessException("This preview belongs to another administrator or batch.");
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync();
        var batch = await db.Set<GrantImportBatch>().SingleOrDefaultAsync(x => x.Id == id && x.AdministratorId == administrator) ?? throw new BusinessException("Import batch unavailable.");
        if (batch.Status == GrantImportStatus.Completed) return;
        if (accepted.UntilUtc <= clock.GetUtcNow().UtcDateTime || batch.ExpiresAtUtc != accepted.UntilUtc) throw new BusinessException("This preview expired. Upload a fresh CSV for validation.");
        if (batch.ErrorCount > 0) throw new BusinessException("Correct every row error and upload a fresh CSV. No licenses were created.");
        var rows = await db.Set<GrantImportRow>().Where(x => x.GrantImportBatchId == id).OrderBy(x => x.RowNumber).ToListAsync();
        if (rows.Count != batch.RowCount || rows.Count is < 1 or > 100) throw new BusinessException("Import data is incomplete.");
        // Validate the entire batch before performing the first grant. The caller owns a single transaction.
        foreach (var row in rows)
        {
            var current = await grants.ResolveGrantAsync(row.CustomerEmail, row.ProductId);
            if (current.User.Id != row.ClientId || Fingerprint(current.User.Id, current.Product) != row.TermsFingerprint)
                throw new BusinessException($"Row {row.RowNumber}: customer or product terms changed. Upload a new preview.");
            if (!allowExisting && await OwnsAsync(current.User.Id, row.ProductId))
                throw new BusinessException($"Row {row.RowNumber}: this customer already owns the product. Confirm intentional additional grants or cancel.");
        }
        foreach (var row in rows)
            row.LicenseId = await grants.GrantWithinTransactionAsync(new() { ClientEmail = row.CustomerEmail, ProductId = row.ProductId, Reason = $"Import {batch.Id}: {batch.Reason}" }, row.LimitOverride, row.ValidityOverride);
        batch.Status = GrantImportStatus.Completed; batch.CompletedAtUtc = clock.GetUtcNow().UtcDateTime;
        audit.Record("GrantImport.Completed", "GrantImportBatch", id, batch.Reason, "Preview", $"Completed; Rows={rows.Count}");
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<GrantImportList> ListAsync(string administrator, SearchQuery query)
    {
        var rows = db.Set<GrantImportBatch>().AsNoTracking().Where(x => x.AdministratorId == administrator);
        if (!string.IsNullOrWhiteSpace(query.Q)) rows = rows.Where(x => x.Id.Contains(query.Q) || x.Reason.Contains(query.Q));
        var items = await rows.OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id).Skip((query.Page - 1) * query.PageSize).Take(query.PageSize + 1).ToListAsync();
        return new(items.Take(query.PageSize).ToList(), query, items.Count > query.PageSize);
    }
}
