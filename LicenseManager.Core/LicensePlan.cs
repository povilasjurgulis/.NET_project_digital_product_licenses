public class LicensePlan
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string NormalizedName { get; set; } = "";
    public int DownloadLimit { get; set; } = 3;
    public int? ValidityDays { get; set; }
    public bool IsArchived { get; set; }
}
