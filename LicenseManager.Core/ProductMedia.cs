public class ProductMedia
{
    public int Id {get;set;}
    public int ProductId {get;set;}
    public Product Product {get;set;}=null!;
    public bool IsCover {get;set;}
    public bool IsPublished {get;set;}
    public string Title {get;set;}="";
    public string Caption {get;set;}="";
    public string AltText {get;set;}="";
    public int DisplayOrder {get;set;}
    public string StorageKey {get;set;}="";
    public string PosterKey {get;set;}="";
    public string ContentType {get;set;}="";
    public long Length {get;set;}
    public int Width {get;set;}
    public int Height {get;set;}
}
