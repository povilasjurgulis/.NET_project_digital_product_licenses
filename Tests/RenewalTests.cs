using System.Net;
using LicenseManager.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using static LicenseManager.Tests.PurchaseWebTests;

namespace LicenseManager.Tests;
public class RenewalTests
{
    internal static readonly IDataProtectionProvider Protection = new EphemeralDataProtectionProvider();
    internal static RenewalService Service(AppDbContext db, TimeProvider clock) => new(db, CurrencyCatalog.Default, new AccountAccess(db,clock), AuditTests.Audit(db), new NotificationService(db,clock),clock,Protection);
    internal static async Task<int> Seed(AppDbContext db, TimeProvider clock, int? days=30)
    {
        var plan=await db.LicensePlans.SingleAsync();plan.ValidityDays=days;await db.SaveChangesAsync();
        var purchase=new PurchaseService(db,clock);int order=(await purchase.CreateOrderAsync("client-a",1))!.Value;await purchase.PayAsync("client-a",order);
        var offer=new RenewalOffer {Name="Extra time and allowance",LicensePlanId=1,AdditionalDays=30,AdditionalDownloads=5,
            Prices=[new(){Currency="EUR",AmountMinor=1001},new(){Currency="USD",AmountMinor=1203}]};db.Add(offer);await db.SaveChangesAsync();return offer.Id;
    }
    private static LicenseManagementTests.FixedClock Clock()=>new(new DateTimeOffset(2030,1,1,12,0,0,TimeSpan.Zero));
    [Fact]
    public async Task Renewal_snapshots_exact_currency_preserves_key_usage_and_original_order_and_replays_once()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=Clock();int offer=await Seed(db,clock);
        var license=await db.Licenses.SingleAsync();Assert.True(license.TryUseDownload());await db.SaveChangesAsync();string key=license.LicenseKey;DateTime? expiry=license.ExpiresAtUtc;
        var service=Service(db,clock);var quote=await service.QuoteAsync("client-a",1,offer,"USD");Assert.Equal(1203,quote.AmountMinor);Assert.Equal(expiry!.Value.AddDays(30),quote.ResultingExpiryUtc);
        string token=service.ReviewToken("client-a",quote);int order=await service.CreateAsync("client-a",1,token);Assert.Equal(order,await service.CreateAsync("client-a",1,token));
        Assert.Equal(3,(await db.Licenses.AsNoTracking().SingleAsync()).DownloadLimit);
        await db.Set<RenewalOffer>().Where(x=>x.Id==offer).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.AdditionalDownloads,100));
        Assert.Equal(PurchaseOutcome.InvalidState,await new PurchaseService(db,clock).PayAsync("client-a",order));
        Assert.Equal(PurchaseOutcome.Paid,await service.PayAsync("client-a",order));Assert.Equal(PurchaseOutcome.AlreadyPaid,await service.PayAsync("client-a",order));
        var result=await db.Licenses.AsNoTracking().SingleAsync();Assert.Equal(key,result.LicenseKey);Assert.Equal(1,result.DownloadCount);Assert.Equal(8,result.DownloadLimit);Assert.Equal(expiry.Value.AddDays(30),result.ExpiresAtUtc);
        Assert.Single(await db.Set<RenewalHistory>().ToListAsync());Assert.Single(await db.OrderItems.ToListAsync());
        var detail=await new PurchaseService(db).GetOrderAsync("client-a",order);Assert.Equal(12.03m,detail!.Total);Assert.Equal("USD",detail.Currency);Assert.Equal(OrderOrigin.Renewal,detail.Origin);
        var report=await new ReportService(db,clock).ReadAsync(new(){From=DateTime.UtcNow.Date.AddDays(-1),To=DateTime.UtcNow.Date.AddDays(1)});Assert.Equal(1203,report.Revenue.Single(x=>x.Kind=="Renewal").TotalMinor);
        Assert.Equal(4700,report.Revenue.Single(x=>x.Kind=="Purchase").TotalMinor);
    }
    [Fact]
    public async Task Ownership_changed_terms_cancel_block_suspend_expiry_and_perpetual_rules_are_enforced()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=Clock();int offer=await Seed(db,clock);var service=Service(db,clock);
        await Assert.ThrowsAsync<BusinessException>(()=>service.QuoteAsync("client-b",1,offer,"EUR"));await Assert.ThrowsAsync<BusinessException>(()=>service.QuoteAsync("client-a",1,offer,"GBP"));
        var quote=await service.QuoteAsync("client-a",1,offer,"EUR");string token=service.ReviewToken("client-a",quote);
        await db.Set<RenewalPrice>().Where(x=>x.Currency=="EUR").ExecuteUpdateAsync(s=>s.SetProperty(x=>x.AmountMinor,1002));
        await Assert.ThrowsAsync<BusinessException>(()=>service.CreateAsync("client-a",1,token));Assert.Single(await db.Orders.ToListAsync());
        quote=await service.QuoteAsync("client-a",1,offer,"EUR");int cancelled=await service.CreateAsync("client-a",1,service.ReviewToken("client-a",quote));
        Assert.Equal(PurchaseOutcome.Cancelled,await new PurchaseService(db,clock).CancelAsync("client-a",cancelled));Assert.Equal(PurchaseOutcome.AlreadyCancelled,await service.PayAsync("client-a",cancelled));Assert.Empty(await db.Set<RenewalHistory>().ToListAsync());
        var l=await db.Licenses.SingleAsync();l.ChangeExpiry(clock.Now.UtcDateTime.AddDays(-1));l.ChangeDownloadLimit(0);await db.SaveChangesAsync();
        var renewed=await service.QuoteAsync("client-a",1,offer,"EUR");Assert.Equal(clock.Now.UtcDateTime.AddDays(30),renewed.ResultingExpiryUtc);
        var terms=await db.Set<RenewalOffer>().SingleAsync();terms.AdditionalDownloads=0;await db.SaveChangesAsync();await Assert.ThrowsAsync<BusinessException>(()=>service.QuoteAsync("client-a",1,offer,"EUR"));
        l.ChangeExpiry(null);await db.SaveChangesAsync();await Assert.ThrowsAsync<BusinessException>(()=>service.QuoteAsync("client-a",1,offer,"EUR"));
        terms.AdditionalDownloads=5;await db.SaveChangesAsync();Assert.Null((await service.QuoteAsync("client-a",1,offer,"EUR")).ResultingExpiryUtc);
        l.Suspend();await db.SaveChangesAsync();await Assert.ThrowsAsync<BusinessException>(()=>service.QuoteAsync("client-a",1,offer,"EUR"));
        l.Activate();var user=await db.Users.SingleAsync(x=>x.Id=="client-a");user.LockoutEnd=clock.Now.AddDays(1);await db.SaveChangesAsync();await Assert.ThrowsAsync<BusinessException>(()=>service.QuoteAsync("client-a",1,offer,"EUR"));
    }
    [Fact]
    public async Task Independent_context_payments_accumulate_and_audit_failure_rolls_everything_back()
    {
        await using var database=await PurchaseDatabase.CreateAsync();var clock=Clock();int first,second,failed;
        await using(var db=database.Open()){
            int offer=await Seed(db,clock);var service=Service(db,clock);var q=await service.QuoteAsync("client-a",1,offer,"EUR");
            first=await service.CreateAsync("client-a",1,service.ReviewToken("client-a",q));second=await service.CreateAsync("client-a",1,service.ReviewToken("client-a",q));failed=await service.CreateAsync("client-a",1,service.ReviewToken("client-a",q));
        }
        await using(var a=database.Open())await using(var b=database.Open()){
            var results=await Task.WhenAll(Task.Run(()=>Service(a,clock).PayAsync("client-a",first)),Task.Run(()=>Service(b,clock).PayAsync("client-a",second)));Assert.All(results,x=>Assert.Equal(PurchaseOutcome.Paid,x));
        }
        await using(var db=database.Open()){
            var before=await db.Licenses.AsNoTracking().SingleAsync();Assert.Equal(13,before.DownloadLimit);
            await db.Database.ExecuteSqlRawAsync("CREATE TRIGGER FailRenewalAudit BEFORE INSERT ON AuditEntries BEGIN SELECT RAISE(ABORT,'test failure'); END;");
            await Assert.ThrowsAsync<DbUpdateException>(()=>Service(db,clock).PayAsync("client-a",failed));db.ChangeTracker.Clear();
            var after=await db.Licenses.AsNoTracking().SingleAsync();Assert.Equal(before.DownloadLimit,after.DownloadLimit);Assert.Equal(before.ExpiresAtUtc,after.ExpiresAtUtc);Assert.Equal(before.LicenseKey,after.LicenseKey);
            Assert.Equal(2,await db.Set<RenewalHistory>().CountAsync());Assert.Equal(2,await db.Notifications.CountAsync(x=>x.EventKey.StartsWith("renewal:")));Assert.Equal(OrderPaymentStatus.Pending,(await db.Orders.SingleAsync(x=>x.OrderId==failed)).PaymentStatus);
        }
    }
    [Fact]
    public async Task Active_offers_can_renew_historical_archived_plans_but_unknown_legacy_plan_is_not_guessed()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=Clock();int offer=await Seed(db,clock);
        var plan=await db.LicensePlans.SingleAsync();plan.IsArchived=true;await db.SaveChangesAsync();var service=Service(db,clock);
        Assert.Single((await service.OffersAsync("client-a",1,"EUR",new())).Items);
        await db.OrderItems.ExecuteUpdateAsync(s=>s.SetProperty(x=>x.LicensePlanIdSnapshot,(int?)null));
        var unknown=await service.OffersAsync("client-a",1,"EUR",new());Assert.Empty(unknown.Items);Assert.Contains("cannot be identified safely",unknown.UnavailableReason);
    }
    [Fact]
    public async Task Busy_renewal_payment_is_retryable_and_history_filters_are_owner_scoped()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using var db=database.Open();var clock=Clock();int offer=await Seed(db,clock);var service=Service(db,clock);
        var quote=await service.QuoteAsync("client-a",1,offer,"EUR");int order=await service.CreateAsync("client-a",1,service.ReviewToken("client-a",quote));
        await using(var lockConnection=new Microsoft.Data.Sqlite.SqliteConnection(database.ConnectionString))
        {
            await lockConnection.OpenAsync();using var transaction=lockConnection.BeginTransaction();
            Assert.Equal(PurchaseOutcome.Retry,await service.PayAsync("client-a",order));transaction.Rollback();
        }
        Assert.Equal(PurchaseOutcome.Paid,await service.PayAsync("client-a",order));
        Assert.Single((await service.HistoryAsync("client-a",1,new(){Currency="EUR",Q="Extra"}))!.Items);
        Assert.Empty((await service.HistoryAsync("client-a",1,new(){Currency="USD"}))!.Items);
        Assert.Null(await service.HistoryAsync("client-b",1,new()));
        await Assert.ThrowsAsync<BusinessException>(()=>service.HistoryAsync("client-a",1,new(){From=new(2030,1,2),To=new(2030,1,1)}));
    }
    [Fact]
    public async Task Renewal_http_uses_owner_csrf_review_and_a_separate_payment_action()
    {
        await using var database=await PurchaseDatabase.CreateAsync();await using(var db=database.Open())await Seed(db,TimeProvider.System);
        await using var factory=new PurchaseWebFactory(database);using var owner=await factory.SignedIn("client-a");using var other=await factory.SignedIn("client-b");
        Assert.Equal(HttpStatusCode.NotFound,(await other.GetAsync("/licenses/1/renew")).StatusCode);
        string checkout=await owner.GetStringAsync("/licenses/1/renew/1");Assert.Contains("10.01 EUR",checkout);Assert.Contains("Create unpaid renewal order",checkout);
        Assert.Equal(HttpStatusCode.BadRequest,(await owner.PostAsync("/licenses/1/renew",new FormUrlEncodedContent([]))).StatusCode);
        var created=await Post(owner,"/licenses/1/renew",checkout);Assert.Equal(HttpStatusCode.Redirect,created.StatusCode);
        string details=await owner.GetStringAsync(created.Headers.Location!);Assert.Contains("/renewals/orders/2/pay",details);Assert.Contains("10.01 EUR",details);
        Assert.Equal(HttpStatusCode.NotFound,(await Post(other,"/renewals/orders/2/pay",await other.GetStringAsync("/Orders"))).StatusCode);
        await Post(owner,"/renewals/orders/2/pay",details);Assert.Contains("Renewal history",await owner.GetStringAsync("/Licenses/Details/1"));
    }
}
