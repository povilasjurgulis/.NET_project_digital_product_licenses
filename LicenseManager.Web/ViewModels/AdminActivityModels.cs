namespace LicenseManager.Web.ViewModels;
public record AdminBadge(string Kind,int Count,string Label);
public record SeenAcknowledgement(string Kind,int Id,long Version);
public record NamedChoice(string Value,string Label);
