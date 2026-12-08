using Microsoft.Extensions.Options;

namespace LicenseManager.Web.Services;

public class CurrencyOptions
{
    public string[] Supported { get; set; } = [];
}

public class CurrencyCatalog
{
    public static CurrencyCatalog Default { get; } = new(Options.Create(new CurrencyOptions()));
    public IReadOnlyList<string> Supported { get; }
    public const int MinorUnitDigits = 2;
    public CurrencyCatalog(IOptions<CurrencyOptions> options)
    {
        string[] codes = options.Value.Supported.Length==0?["EUR","USD","GBP"]:options.Value.Supported;
        if (codes.Length == 0 || !codes.Contains("EUR") || codes.Distinct().Count() != codes.Length ||
            codes.Any(x => !System.Text.RegularExpressions.Regex.IsMatch(x, "^[A-Z]{3}$")))
            throw new InvalidOperationException("Configure distinct three-letter currency codes including EUR, with two minor-unit digits.");
        Supported = codes;
    }
    public string Validate(string code) => Supported.Contains(code) ? code : throw new BusinessException("Choose a supported currency.");
    public decimal? Price(Product product, string currency)
    {
        Validate(currency);
        return currency == "EUR" ? product.HasEurPrice ? product.Price : null :
            product.CurrencyPrices.SingleOrDefault(x => x.Currency == currency) is { } p ? Money.Euros(p.AmountMinor) : null;
    }
    public long Minor(decimal amount)
    {
        if (amount < 0 || amount > 1_000_000_000m || decimal.Round(amount, MinorUnitDigits) != amount)
            throw new BusinessException("Enter a non-negative amount with up to two decimal places.");
        return Money.Cents(amount);
    }
}
