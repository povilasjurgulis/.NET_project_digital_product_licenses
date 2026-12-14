using System.ComponentModel.DataAnnotations;
namespace LicenseManager.Web.ViewModels;

public class GrantImportUpload
{
    [Required] public IFormFile? File { get; set; }
    [Required, StringLength(400)] public string Reason { get; set; } = "";
}
public record GrantImportList(List<GrantImportBatch> Items, SearchQuery Query, bool HasNext);
public record GrantImportDetails(GrantImportBatch Batch, List<GrantImportRow> Rows, int Page, bool HasNext, string ConfirmationToken);
