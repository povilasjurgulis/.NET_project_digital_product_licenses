// EUR remains in the existing Products.Price column, so there is no second EUR source.
public class ProductPrice : ICurrencyPrice
{
    public PriceMode Mode { get; set; }
    public int ProductId { get; set; }
    public string Currency { get; set; } = "";
    public long AmountMinor { get; set; }
}
public class AdminSeenItem
{
    public string AdminId { get; set; } = "";
    public string Kind { get; set; } = "";
    public int EntityId { get; set; }
    public long Version { get; set; }
    public DateTime SeenAtUtc { get; set; }
}
