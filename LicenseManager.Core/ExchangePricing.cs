public enum PriceMode { Manual, Automatic, Unavailable }
public interface ICurrencyPrice
{
    string Currency { get; set; }
    long AmountMinor { get; set; }
    PriceMode Mode { get; set; }
}
public class ExchangeRateSet
{
    public long Id { get; set; }
    public string Source { get; set; } = "Frankfurter v2 / ECB";
    public DateTime EffectiveDateUtc { get; set; }
    public DateTime RetrievedAtUtc { get; set; }
    public decimal UsdPerEur { get; set; }
    public decimal GbpPerEur { get; set; }
}
public class ExchangeRateRefresh
{
    public int Id { get; set; }
    public DateTime? AttemptedAtUtc { get; set; }
    public bool Succeeded { get; set; }
    public string Message { get; set; } = "Not refreshed yet";
}
public class CurrencyPreference
{
    public string ClientId { get; set; } = "";
    public string? Currency { get; set; }
}
