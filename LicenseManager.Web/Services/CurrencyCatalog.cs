using Microsoft.Extensions.Options;

namespace LicenseManager.Web.Services;

public class CurrencyOptions
{
    public string[] Supported { get; set; } = [];
}

public record ResolvedPrice(long? AmountMinor, string Currency, PriceMode Mode, string? Reason=null, decimal? Rate=null, DateTime? RateDateUtc=null, string? Source=null, long? BaseAmountMinor=null)
{
    public string Provenance => System.Text.Json.JsonSerializer.Serialize(new{Currency,Mode,Rate,RateDateUtc,Source,BaseAmountMinor});
}
public class CurrencyCatalog
{
    public static CurrencyCatalog Default { get; } = new(Options.Create(new CurrencyOptions()));
    public IReadOnlyList<string> Supported { get; }
    public const int MinorUnitDigits = 2;
    private readonly AppDbContext? db;
    private readonly TimeProvider clock;
    private readonly int maxAge;
    private Task? load;
    private ExchangeRateSet? rates;
    public bool HasCurrentRates=>rates is not null && rates.UsdPerEur>0 && rates.GbpPerEur>0 && (clock.GetUtcNow().UtcDateTime.Date-rates.EffectiveDateUtc.Date).Days<=maxAge && rates.EffectiveDateUtc.Date<=clock.GetUtcNow().UtcDateTime.Date;
    public ExchangeRateSet? RateSet => rates;
    public CurrencyCatalog(IOptions<CurrencyOptions> options, AppDbContext? database=null, TimeProvider? time=null, IOptions<ExchangeRateOptions>? exchange=null)
    {
        string[] codes=options.Value.Supported.Length==0?["EUR","USD","GBP"]:options.Value.Supported;
        if(!codes.Order().SequenceEqual(new[]{"EUR","GBP","USD"}))throw new InvalidOperationException("Supported currencies must be EUR, USD and GBP.");
        Supported=codes;db=database;clock=time??TimeProvider.System;maxAge=Math.Clamp(exchange?.Value.MaximumAgeDays??7,0,30);
    }
    public Task LoadAsync()=>load??=LoadOnceAsync();
    public async Task RevalidateQuoteAsync(){load=null;await LoadAsync();}
    private async Task LoadOnceAsync()
    {
        if(db is not null)rates=await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.FirstOrDefaultAsync(
            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(db.Set<ExchangeRateSet>()).OrderByDescending(x=>x.Id));
    }
    public string Validate(string code)=>Supported.Contains(code)?code:throw new BusinessException("Choose a supported currency.");
    public ResolvedPrice Resolve(long? eur,IEnumerable<ICurrencyPrice> prices,string currency)
    {
        Validate(currency);
        if(currency=="EUR")return new(eur,currency,eur.HasValue?PriceMode.Manual:PriceMode.Unavailable,eur.HasValue?null:"No EUR base price is configured.");
        var input=prices.SingleOrDefault(x=>x.Currency==currency);
        if(input is null || input.Mode==PriceMode.Unavailable)return new(null,currency,PriceMode.Unavailable,$"Unavailable in {currency}.");
        if(input.Mode==PriceMode.Manual)return new(input.AmountMinor,currency,PriceMode.Manual);
        if(eur is null)return new(null,currency,PriceMode.Automatic,"Automatic conversion needs an EUR base price.");
        if(!HasCurrentRates)
            return new(null,currency,PriceMode.Automatic,"Automatic conversion is unavailable: no current ECB rates. Choose EUR or contact support.");
        decimal rate=currency=="USD"?rates!.UsdPerEur:rates!.GbpPerEur;
        decimal value=Money.Euros(eur.Value)*rate;
        if(value>1_000_000_000m)return new(null,currency,PriceMode.Automatic,"The converted price exceeds the supported range.");
        return new(Money.Cents(value),currency,PriceMode.Automatic,Rate:rate,RateDateUtc:rates.EffectiveDateUtc,Source:rates.Source,BaseAmountMinor:eur);
    }
    public ResolvedPrice Resolve(Product p,string currency)=>Resolve(p.HasEurPrice?Money.Cents(p.Price):null,p.CurrencyPrices,currency);
    public ResolvedPrice Resolve(IEnumerable<ICurrencyPrice> prices,string currency)
    {
        var list=prices.ToList();var eur=list.SingleOrDefault(x=>x.Currency=="EUR");
        return Resolve(eur is not null && eur.Mode==PriceMode.Manual?eur.AmountMinor:null,list,currency);
    }
    public decimal? Price(Product product,string currency)=>Resolve(product,currency).AmountMinor is long amount?Money.Euros(amount):null;
    public long Minor(decimal amount)
    {
        if(amount<0 || amount>1_000_000_000m || decimal.Round(amount,MinorUnitDigits)!=amount)throw new BusinessException("Enter a non-negative amount with up to two decimal places.");
        return Money.Cents(amount);
    }
    public PriceMode Mode(CurrencyPriceInput input)=>input.Mode??(input.Amount.HasValue?PriceMode.Manual:PriceMode.Unavailable);
    public void Apply<T>(ICollection<T> rows,IEnumerable<CurrencyPriceInput> inputs) where T:class,ICurrencyPrice,new()
    {
        foreach(var input in inputs){ValidateInput(input);var row=rows.SingleOrDefault(x=>x.Currency==input.Currency);
            if(row is null){row=new T{Currency=input.Currency};rows.Add(row);}
            row.Mode=Mode(input);row.AmountMinor=row.Mode==PriceMode.Manual?Minor(input.Amount!.Value):0;
        }
    }
    public void ValidateInput(CurrencyPriceInput input)
    {
        Validate(input.Currency);var mode=Mode(input);
        if(!Enum.IsDefined(mode)||input.Currency=="EUR" && mode==PriceMode.Automatic)throw new BusinessException("Choose a valid price mode. EUR is the base price.");
        if(mode==PriceMode.Manual){if(input.Amount is null)throw new BusinessException($"Enter the manual {input.Currency} price.");Minor(input.Amount.Value);}
    }
}
public class PricingContextFilter(CurrencyCatalog currencies) : Microsoft.AspNetCore.Mvc.Filters.IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context,Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next)
    {await currencies.LoadAsync();await next();}
}
