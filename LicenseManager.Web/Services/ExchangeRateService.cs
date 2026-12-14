using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LicenseManager.Web.Services;

public class ExchangeRateOptions
{
    public bool RefreshEnabled { get; set; }
    public int RefreshMinutes { get; set; } = 360;
    public int MaximumAgeDays { get; set; } = 7;
}
public class FrankfurterClient(HttpClient http, TimeProvider clock)
{
    public const string Endpoint = "https://api.frankfurter.dev/v2/providers/ecb/rates?base=EUR&quotes=USD,GBP";
    public async Task<ExchangeRateSet> ReadAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync(Endpoint, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > 32768) throw new BusinessException("The rate response exceeded the size limit.");
        await using var input = await response.Content.ReadAsStreamAsync(ct);
        using var data = new MemoryStream(); byte[] buffer = new byte[4096]; int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            if (data.Length + read > 32768) throw new BusinessException("The rate response exceeded the size limit.");
            await data.WriteAsync(buffer.AsMemory(0,read),ct);
        }
        using var json = JsonDocument.Parse(data.ToArray(), new JsonDocumentOptions { MaxDepth=8 });
        if (json.RootElement.ValueKind != JsonValueKind.Array || json.RootElement.GetArrayLength()!=2) throw new BusinessException("The ECB response must contain USD and GBP rates.");
        var rates = new Dictionary<string,decimal>(); DateTime? date=null;
        foreach (var row in json.RootElement.EnumerateArray())
        {
            string? quote=row.GetProperty("quote").GetString();
            if(row.GetProperty("base").GetString()!="EUR" || quote is not ("USD" or "GBP") || rates.ContainsKey(quote) ||
               !row.GetProperty("rate").TryGetDecimal(out decimal value) || value<=0 || value>10000 ||
               !DateTime.TryParseExact(row.GetProperty("date").GetString(),"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out DateTime current))
                throw new BusinessException("Invalid ECB rate data.");
            current=DateTime.SpecifyKind(current,DateTimeKind.Utc);
            if(current>clock.GetUtcNow().UtcDateTime.Date || date.HasValue && date.Value!=current)throw new BusinessException("The ECB rates do not share a valid effective date.");
            date=current; rates.Add(quote,value);
        }
        return new(){EffectiveDateUtc=date!.Value,RetrievedAtUtc=clock.GetUtcNow().UtcDateTime,UsdPerEur=rates["USD"],GbpPerEur=rates["GBP"]};
    }
}
public class ExchangeRateService(AppDbContext db, FrankfurterClient client, TimeProvider clock, AuditService audit)
{
    public Task<ExchangeRateSet?> LatestAsync()=>db.Set<ExchangeRateSet>().AsNoTracking().OrderByDescending(x=>x.Id).FirstOrDefaultAsync();
    public Task<ExchangeRateRefresh?> StatusAsync()=>db.Set<ExchangeRateRefresh>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==1);
    public async Task<bool> RefreshAsync(string actor, CancellationToken ct=default)
    {
        ExchangeRateSet? rates=null; string? error=null;
        try{rates=await client.ReadAsync(ct);}
        catch(Exception ex) when(ex is HttpRequestException or JsonException or BusinessException or KeyNotFoundException or InvalidOperationException || ex is OperationCanceledException && !ct.IsCancellationRequested)
        {error="Refresh failed. The last successful rate set is unchanged.";}
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var state=await db.Set<ExchangeRateRefresh>().SingleOrDefaultAsync(x=>x.Id==1,ct);
        if(state is null){state=new(){Id=1};db.Add(state);}
        state.AttemptedAtUtc=clock.GetUtcNow().UtcDateTime;state.Succeeded=rates is not null;
        state.Message=error??"ECB rates refreshed.";
        if(rates is not null)db.Add(rates);
        audit.Record("ExchangeRates.Refresh","ExchangeRateRefresh","1","Exchange rate refresh","",rates is null?state.Message:$"Source={rates.Source}; Effective={rates.EffectiveDateUtc:yyyy-MM-dd}",systemActor:actor);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return state.Succeeded;
    }
}
public class ExchangeRateWorker(IServiceScopeFactory scopes,IOptions<ExchangeRateOptions> options,IHostEnvironment env,ILogger<ExchangeRateWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!options.Value.RefreshEnabled || env.IsEnvironment("Testing"))return;
        using var timer=new PeriodicTimer(TimeSpan.FromMinutes(Math.Clamp(options.Value.RefreshMinutes,15,1440)));
        try{
            do{
                using var scope=scopes.CreateScope();
                try{await scope.ServiceProvider.GetRequiredService<ExchangeRateService>().RefreshAsync("system:exchange-rates",stoppingToken);}
                catch(Exception ex) when(ex is not OperationCanceledException){logger.LogError("Exchange rate refresh could not be saved; the last successful rate set remains available.");}
            }while(await timer.WaitForNextTickAsync(stoppingToken));
        }catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){}
    }
}
