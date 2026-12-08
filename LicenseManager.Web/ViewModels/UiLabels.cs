namespace LicenseManager.Web.ViewModels;

public static class UiLabels
{
    public static string Category(Category category)=>category.Id==1 && category.Name=="Be kategorijos" && category.NormalizedName=="BE KATEGORIJOS"?"Uncategorized":category.Name;
    public static string Plan(string name)=>name=="Standartinis"?"Standard":name;
    public static string Kind(string kind)=>kind=="Presetai"?"Presets":kind;
    public static string Reset(ResetDecision decision)=>decision==ResetDecision.Rejected?"Declined":decision.ToString();
}
