public class ProductBundle
{
    public int Id {get;set;}
    public string Name {get;set;}="";
    public string Description {get;set;}="";
    public bool IsArchived {get;set;}
    public string Revision {get;set;}=Guid.NewGuid().ToString("N");
    public List<BundleComponent> Components {get;set;}=[];
    public List<BundlePrice> Prices {get;set;}=[];
}
public class BundleComponent
{
    public int ProductBundleId {get;set;}
    public int ProductId {get;set;}
    public Product Product {get;set;}=null!;
}
public class BundlePrice : ICurrencyPrice
{
    public PriceMode Mode { get; set; }
    public int ProductBundleId {get;set;}
    public string Currency {get;set;}="";
    public long AmountMinor {get;set;}
}
public class BundleCartItem
{
    public int Id {get;set;}
    public string ClientId {get;set;}="";
    public int ProductBundleId {get;set;}
    public ProductBundle Bundle {get;set;}=null!;
}
