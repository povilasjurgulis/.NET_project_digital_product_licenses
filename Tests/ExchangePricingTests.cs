using System.Net;
using System.Text;
using System.Text.Json;
using System.Security.Claims;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.DataProtection;
using static LicenseManager.Tests.PurchaseWebTests;
namespace LicenseManager.Tests;
public class ExchangePricingTests
{
    private static LicenseManagementTests.FixedClock Clock()=>new(new DateTimeOffset(2026,12,14,12,0,0,TimeSpan.Zero));
    internal static CurrencyCatalog Catalog(AppDbContext db,TimeProvider clock)=>new(Options.Create(new CurrencyOptions()),db,clock);
    internal static void Rate(AppDbContext db,TimeProvider clock,decimal usd=1.125m,decimal gbp=.8m,int age=0)=>db.Add(new ExchangeRateSet{EffectiveDateUtc=clock.GetUtcNow().UtcDateTime.Date.AddDays(-age),RetrievedAtUtc=clock.GetUtcNow().UtcDateTime,UsdPerEur=usd,GbpPerEur=gbp});
    private sealed class Responses(Func<HttpResponseMessage> response):HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){Assert.Equal(FrankfurterClient.Endpoint,request.RequestUri!.ToString());Assert.Empty(request.Headers);return Task.FromResult(response());}
    }
    [Theory]
    [InlineData("en-US","USD")][InlineData("en-GB","GBP")][InlineData("lt-LT","EUR")][InlineData("en","EUR")][InlineData(null,"EUR")][InlineData("ja-JP","EUR")][InlineData("broken_locale","EUR")][InlineData("en-US;q=0.8,en-GB;q=0.8","EUR")][InlineData("en-GB,en-US;q=0.5","GBP")]
    public void Locale_is_a_region_suggestion_with_safe_fallback(string? locale,string expected)=>Assert.Equal(expected,CurrencySelection.Suggest(locale));
    [Theory]
    [InlineData("Europe/Vilnius","EUR")][InlineData("Europe/London","GBP")][InlineData("Europe/Berlin","EUR")]
    [InlineData("America/New_York","USD")][InlineData("UTC",null)][InlineData("Europe/Unknown",null)][InlineData(null,null)]
    public void Regional_time_zone_refines_language_without_treating_UTC_as_a_location(string? zone,string? expected)=>Assert.Equal(expected,CurrencySelection.SuggestFromTimeZone(zone));
    [Fact]
    public async Task British_browser_in_Vilnius_gets_EUR_but_detection_never_overwrites_manual_preference_or_cart()
    {
        await using var database=await PurchaseDatabase.CreateAsync();
        await using(var db=database.Open()){db.AddRange(new ProductPrice{ProductId=1,Currency="GBP",AmountMinor=5500},new ProductPrice{ProductId=1,Currency="USD",AmountMinor=6000});await db.SaveChangesAsync();}
        await using var factory=new PurchaseWebFactory(database);using var client=await factory.SignedIn("client-a");client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-GB");
        string page=await client.GetStringAsync("/Products");Assert.Contains("Automatic (GBP)",page);
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PostAsync("/currency",new FormUrlEncodedContent(new Dictionary<string,string>{{"currency","auto"},{"detectOnly","true"},{"browserTimeZone","Europe/Vilnius"}}))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,(await Post(client,"/currency",page,("currency","auto"),("detectOnly","true"),("browserTimeZone","Europe/Vilnius"))).StatusCode);
        page=await client.GetStringAsync("/Products");Assert.Contains("Automatic (EUR)",page);Assert.Contains("47.00 EUR",page);
        await Post(client,"/currency",page,("currency","USD"));
        await Post(client,"/currency",page,("currency","auto"),("detectOnly","true"),("browserTimeZone","Europe/London"));
        page=await client.GetStringAsync("/Products");Assert.Contains("60.00 USD",page);
        await Post(client,"/cart/items",page,("productId","1"));await Post(client,"/currency",page,("currency","auto"));
        await Post(client,"/currency",page,("currency","auto"),("detectOnly","true"),("browserTimeZone","Europe/Vilnius"));
        Assert.Contains("60.00 USD",await client.GetStringAsync("/cart"));
        await using var verify=database.Open();Assert.Equal("USD",(await verify.CartStates.SingleAsync()).Currency);Assert.Null((await verify.Set<CurrencyPreference>().SingleAsync()).Currency);
        Assert.Equal(HttpStatusCode.BadRequest,(await Post(client,"/currency",page,("currency","auto"),("detectOnly","true"),("browserTimeZone",new string('x',101)))).StatusCode);
    }
    [Fact]
    public async Task Cached_rates_modes_rounding_zero_missing_base_and_calendar_age_are_explicit()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=Clock();Rate(db,clock,age:7);await db.SaveChangesAsync();var catalog=Catalog(db,clock);await catalog.LoadAsync();
        var product=new Product("Round",.04m){CurrencyPrices=[new(){Currency="USD",Mode=PriceMode.Automatic},new(){Currency="GBP",Mode=PriceMode.Unavailable}]};
        Assert.Equal(5,catalog.Resolve(product,"USD").AmountMinor);Assert.Null(catalog.Resolve(product,"GBP").AmountMinor);
        product.Price=0;Assert.Equal(0,catalog.Resolve(product,"USD").AmountMinor);product.HasEurPrice=false;Assert.Null(catalog.Resolve(product,"USD").AmountMinor);
        product.CurrencyPrices[0].Mode=PriceMode.Manual;product.CurrencyPrices[0].AmountMinor=0;Assert.Equal(0,catalog.Resolve(product,"USD").AmountMinor);
        product.HasEurPrice=true;product.CurrencyPrices[0].Mode=PriceMode.Automatic;clock.Now=clock.Now.AddDays(1);Assert.Null(catalog.Resolve(product,"USD").AmountMinor);Assert.Contains("current ECB",catalog.Resolve(product,"USD").Reason!);
        var empty=CurrencyCatalog.Default.Resolve(product,"USD");Assert.Null(empty.AmountMinor);
        Assert.Throws<BusinessException>(()=>catalog.ValidateInput(new(){Currency="EUR",Mode=PriceMode.Automatic}));Assert.Throws<BusinessException>(()=>catalog.ValidateInput(new(){Currency="USD",Mode=PriceMode.Manual}));Assert.Throws<BusinessException>(()=>catalog.Minor(.001m));
    }
    [Fact]
    public async Task Refresh_validates_responses_and_failure_preserves_last_successful_rates()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=Clock();string payload="[{\"date\":\"2026-12-11\",\"base\":\"EUR\",\"quote\":\"USD\",\"rate\":1.082},{\"date\":\"2026-12-11\",\"base\":\"EUR\",\"quote\":\"GBP\",\"rate\":0.83505}]";
        using var http=new HttpClient(new Responses(()=>new(HttpStatusCode.OK){Content=new StringContent(payload,Encoding.UTF8,"application/json")}));var service=new ExchangeRateService(db,new(http,clock),clock,AuditTests.Audit(db));
        Assert.True(await service.RefreshAsync("test-admin"));Assert.Single(await db.Set<ExchangeRateSet>().ToListAsync());
        foreach(string invalid in new[]{"[]",payload.Replace("1.082","0"),payload.Replace("GBP","USD"),payload.Replace("2026-12-11","2027-01-01"),"{}",new string('x',32769)}){
            payload=invalid;Assert.False(await service.RefreshAsync("test-admin"));Assert.Single(await db.Set<ExchangeRateSet>().ToListAsync());}
        using var failed=new HttpClient(new Responses(()=>new(HttpStatusCode.ServiceUnavailable)));
        Assert.False(await new ExchangeRateService(db,new(failed,clock),clock,AuditTests.Audit(db)).RefreshAsync("test-admin"));
        Assert.Equal(1.082m,(await service.LatestAsync())!.UsdPerEur);Assert.False((await service.StatusAsync())!.Succeeded);
    }
    [Fact]
    public async Task Preferences_survive_navigation_and_auto_mode_never_changes_a_populated_cart()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using(var db=database.Open()){db.Add(new ProductPrice{ProductId=1,Currency="USD",AmountMinor=6000});await db.SaveChangesAsync();}
        await using var factory=new PurchaseWebFactory(database);using var client=await factory.SignedIn("client-a");client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US");
        string store=await client.GetStringAsync("/Products");Assert.Contains("60.00 USD",store);
        await Post(client,"/currency",store,("currency","EUR"));Assert.Contains("47.00 EUR",await client.GetStringAsync("/Products"));
        await Post(client,"/cart/items",store,("productId","1"));await Post(client,"/currency",store,("currency","auto"));Assert.Contains("47.00 EUR",await client.GetStringAsync("/cart"));
        await Post(client,"/currency",store,("currency","USD"));Assert.Contains("60.00 USD",await client.GetStringAsync("/cart"));
        await Post(client,"/currency",store,("currency","GBP"));Assert.Contains("60.00 USD",await client.GetStringAsync("/cart"));
        await using var verify=database.Open();Assert.Equal("USD",(await verify.Set<CurrencyPreference>().SingleAsync()).Currency);Assert.Equal("USD",(await verify.CartStates.SingleAsync()).Currency);
    }
    [Fact]
    public async Task Converted_cart_checkout_order_and_API_agree_and_rate_changes_require_review_without_repricing_history()
    {
        await using var database=await PurchaseDatabase.CreateAsync();var clock=Clock();string fingerprint;int order;
        await using(var db=database.Open()){
            Rate(db,clock);db.Add(new ProductPrice{ProductId=1,Currency="USD",Mode=PriceMode.Automatic});db.Add(new Coupon{Code="PERCENT",Kind=CouponKind.Percentage,Value=10});db.Add(new Coupon{Code="FIXED",Kind=CouponKind.Fixed,Value=2,Currency="EUR"});await db.SaveChangesAsync();
            var catalog=Catalog(db,clock);await new CartService(db,catalog).AddAsync("client-a",1,"USD");await new CartService(db,catalog).CouponAsync("client-a","PERCENT");
            var quote=await new PricingService(db,clock,catalog).QuoteAsync("client-a");Assert.Equal(52.88m,quote.Subtotal);Assert.Equal(47.59m,quote.Total);fingerprint=quote.Fingerprint;
            var api=await new IntegrationService(db,new(db),catalog,clock).CatalogAsync(new(),"USD");Assert.Contains("5288",JsonSerializer.Serialize(api));
            order=(await new PurchaseService(db,clock,catalog).CreateCheckoutAsync("client-a",Guid.NewGuid().ToString("N"),expectedFingerprint:fingerprint))!.Value;
            Assert.Contains("1.125",(await db.OrderItems.SingleAsync()).PriceProvenance!);
            await Assert.ThrowsAsync<BusinessException>(()=>new CartService(db,catalog).CouponAsync("client-a","FIXED"));
            // A rate refresh between request preload and the order transaction must invalidate the old quote too.
            await using(var refresher=database.Open()){Rate(refresher,clock,usd:1.2m);await refresher.SaveChangesAsync();}
            await Assert.ThrowsAsync<BusinessException>(()=>new PurchaseService(db,clock,catalog).CreateCheckoutAsync("client-a",Guid.NewGuid().ToString("N"),expectedFingerprint:fingerprint));
        }
        await using(var db=database.Open()){Rate(db,clock,usd:1.2m);await db.SaveChangesAsync();}
        await using(var db=database.Open()){
            var catalog=Catalog(db,clock);await Assert.ThrowsAsync<BusinessException>(()=>new PurchaseService(db,clock,catalog).CreateCheckoutAsync("client-a",Guid.NewGuid().ToString("N"),expectedFingerprint:fingerprint));
            Assert.Equal(PurchaseOutcome.Paid,await new PurchaseService(db,clock,catalog).PayAsync("client-a",order));var history=await new PurchaseService(db).GetOrderAsync("client-a",order);Assert.Equal("USD",history!.Currency);Assert.Equal(47.59m,history.Total);Assert.Single(await db.Licenses.ToListAsync());
        }
    }
    [Fact]
    public async Task Bundle_allocation_and_renewals_share_resolver_and_snapshot_accepted_conversion()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=Clock();Rate(db,clock,usd:1.125m);
        var bundle=new ProductBundle{Name="Converted",Components=[new(){ProductId=2},new(){ProductId=3}],Prices=[new(){Currency="EUR",AmountMinor=1001},new(){Currency="USD",Mode=PriceMode.Automatic}]};db.Add(bundle);await db.SaveChangesAsync();
        var catalog=Catalog(db,clock);await new BundleService(db,catalog,AuditTests.Audit(db)).AddAsync("client-a",bundle.Id,"USD");var quote=await new PricingService(db,clock,catalog).QuoteAsync("client-a");Assert.Equal(11.26m,quote.Total);Assert.Equal(1126,quote.Lines.Sum(x=>Money.Cents(x.Price)));Assert.All(quote.Lines,x=>Assert.Contains("ECB",x.PriceProvenance!));
        await new CartService(db,catalog).ClearAsync("client-a");await new CartService(db,catalog).SwitchCurrencyAsync("client-a","EUR");
        int offer=await RenewalTests.Seed(db,clock);var price=await db.Set<RenewalPrice>().SingleAsync(x=>x.RenewalOfferId==offer && x.Currency=="USD");price.Mode=PriceMode.Automatic;await db.SaveChangesAsync();
        var renewals=new RenewalService(db,catalog,new(db,clock),AuditTests.Audit(db),new(db,clock),clock,new EphemeralDataProtectionProvider());var preview=await renewals.QuoteAsync("client-a",1,offer,"USD");Assert.Equal(1126,preview.AmountMinor);string stale=renewals.ReviewToken("client-a",preview);
        await using(var refresher=database.Open()){Rate(refresher,clock,usd:1.2m);await refresher.SaveChangesAsync();}
        await Assert.ThrowsAsync<BusinessException>(()=>renewals.CreateAsync("client-a",1,stale));preview=await renewals.QuoteAsync("client-a",1,offer,"USD");Assert.Equal(1201,preview.AmountMinor);
        int order=await renewals.CreateAsync("client-a",1,renewals.ReviewToken("client-a",preview));
        Assert.Contains("ECB",(await db.Set<RenewalPurchase>().SingleAsync()).PriceProvenance!);Assert.Equal(PurchaseOutcome.Paid,await renewals.PayAsync("client-a",order));Assert.Single(await db.Licenses.ToListAsync());
        clock.Now=clock.Now.AddDays(8);var unavailable=await renewals.OffersAsync("client-a",1,"USD",new());Assert.Empty(unavailable.Items);Assert.Contains("current ECB rates",unavailable.UnavailableReason!);
    }
}
