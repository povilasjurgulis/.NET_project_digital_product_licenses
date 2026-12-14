using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using LicenseManager.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options=>options.Filters.Add<PricingContextFilter>());

// Sukuriame kelią iki duomenų bazės failo (SQLite duomenų bazės failas licensemanager.db).
string databasePath = builder.Configuration["Database:Path"] ?? Path.Combine(
    builder.Environment.ContentRootPath,
    "licenseManager.db"
);

// Užregistruojamas AppDbContext, kad jį būtų galima naudoti kitose klasėse (pvz., Controller).
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite($"Data Source={databasePath};Default Timeout=5")); // Ribotas SQLite užrakto laukimas.

// Konfigūruojame naudotojų registraciją, prisijungimą ir roles: 
builder.Services
    .AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false; // Leidžia prisijungti nepatvirtinus paskyros su email
        options.User.RequireUniqueEmail = true; // Kiekvienas naudotojas turi turėti unikalų email
        options.Password.RequiredLength = 8; // Minimalus slaptažodžio ilgis - 8 simboliai
    })
    .AddRoles<IdentityRole>() // Prideda rolių valdymą
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddRazorPages();
builder.Services.AddScoped<IPurchaseService, PurchaseService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<AuditReader>();
builder.Services.AddScoped<ProductAdminService>();
builder.Services.Configure<PublicMediaOptions>(builder.Configuration.GetSection("PublicMedia"));
builder.Services.AddScoped<PublicMediaStorage>();
builder.Services.AddScoped<ProductMediaService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection("FileStorage"));
builder.Services.AddScoped<IFileStorage, LocalFileStorage>();
builder.Services.AddScoped<ReleaseService>();
builder.Services.AddScoped<LicensePlanService>();
builder.Services.AddScoped<LicenseAdminService>();
builder.Services.AddScoped<DownloadService>();
builder.Services.AddScoped<LibraryService>();
builder.Services.Configure<CurrencyOptions>(builder.Configuration.GetSection("Currencies"));
builder.Services.AddScoped<CurrencyCatalog>();
builder.Services.AddScoped<PricingContextFilter>();
builder.Services.Configure<ExchangeRateOptions>(builder.Configuration.GetSection("ExchangeRates"));
builder.Services.AddHttpClient<FrankfurterClient>(http=>http.Timeout=TimeSpan.FromSeconds(15));
builder.Services.AddScoped<ExchangeRateService>();
builder.Services.AddHostedService<ExchangeRateWorker>();
builder.Services.AddScoped<CurrencySelection>();
builder.Services.AddScoped<CheckoutReviewService>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<CouponAdminService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<AccountAccess>();
builder.Services.AddScoped<SupportService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<AdminActivityService>();
builder.Services.ConfigureApplicationCookie(options => options.Events.OnValidatePrincipal = AccountAccess.ValidateCookieAsync);
long uploadLimit = Math.Clamp(builder.Configuration.GetValue<long?>("FileStorage:MaxUploadBytes") ?? 100L * 1024 * 1024, 4, 100L * 1024 * 1024);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options => options.MultipartBodyLengthLimit = uploadLimit + 1024 * 1024);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 101L * 1024 * 1024);

builder.Services.AddScoped<ApiKeyService>();
builder.Services.AddScoped<IntegrationService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<DemoSeedService>();
builder.Services.AddScoped<BundleService>();
builder.Services.AddScoped<RenewalOfferService>();
builder.Services.AddScoped<RenewalService>();
builder.Services.AddScoped<GrantImportService>();
builder.Services.AddScoped<ExpiryReminderService>();
builder.Services.AddScoped<LicenseLifecycleService>();
builder.Services.Configure<ReminderOptions>(builder.Configuration.GetSection("Reminders"));
builder.Services.AddHostedService<ExpiryReminderWorker>();
builder.Services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, ApiKeyAuthentication>(ApiKeyAuthentication.SchemeName, _ => {});
builder.Services.AddAuthorization(options => {
    foreach(var scope in ApiKeyService.AllowedScopes)
        options.AddPolicy(scope, policy => policy.AddAuthenticationSchemes(ApiKeyAuthentication.SchemeName).RequireAuthenticatedUser().RequireClaim("scope",scope));
});
builder.Services.AddRateLimiter(options => {
    options.AddPolicy("Integration", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.HasClaim(x=>x.Type=="api_key_id") ? "owner:"+context.User.FindFirstValue(ClaimTypes.NameIdentifier) : "ip:"+context.Connection.RemoteIpAddress,
        _ => new FixedWindowRateLimiterOptions {PermitLimit=60, Window=TimeSpan.FromMinutes(1), QueueLimit=0,AutoReplenishment=true}));
    options.OnRejected=async (context,ct)=> {
        context.HttpContext.Response.StatusCode=429;
        context.HttpContext.Response.Headers.RetryAfter="60";
        await context.HttpContext.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails {Status=429,Title="Too many requests. Try again shortly."},options:(System.Text.Json.JsonSerializerOptions?)null,contentType:"application/problem+json",cancellationToken:ct);
    };
});
var app = builder.Build();

app.UseRequestLocalization("en-GB"); // Consistent English UI and number formatting; stored UTC values are unchanged.


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseStatusCodePages(async context => {
    if(context.HttpContext.Request.Path.StartsWithSegments("/api"))
        await context.HttpContext.Response.WriteAsJsonAsync(new Microsoft.AspNetCore.Mvc.ProblemDetails {Status=context.HttpContext.Response.StatusCode,Title="The API resource is unavailable."}, options:(System.Text.Json.JsonSerializerOptions?)null,contentType:"application/problem+json");
});
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // Nustato, kas yra prisijungęs
app.UseAuthorization();
app.UseRateLimiter(); // Policies have already authenticated the API key owner.

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Užregistruojami Razor Pages maršrutai (pvz. prisijungimui ir registracijai):
app.MapRazorPages();

// Šis kodas leidžia per terminalo argumentą --assign-admin priskirti administratoriaus teises:
if (args.Contains("--assign-admin")) // Patikrinamas paleidimo argumentas
{
    if (!app.Environment.IsDevelopment()) // Patikrinama programos aplinka
    {
        throw new InvalidOperationException(
            "Ši komanda skirta Development aplinkai.");
    }

    string? adminEmail = app.Configuration["AdminSetup:Email"]; // Gaunamas admin email

    if (string.IsNullOrWhiteSpace(adminEmail)) // Patikrinama, ar email nurodytas
    {
        throw new InvalidOperationException(
            "Nenurodytas AdminSetup:Email nustatymas.");
    }

    await AdminSetup.AssignAsync(app.Services, adminEmail); // Priskiriame admin rolė

    Console.WriteLine("Administratoriaus teisės priskirtos.");

    return;
}

if (args.Contains("--seed-demo"))
{
    if(!app.Environment.IsDevelopment())throw new InvalidOperationException("Demo seed is only available in Development.");
    using var scope=app.Services.CreateScope();
    // Deliberate CLI operation only: no automatic migrations or seeding on normal startup.
    if((await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetPendingMigrationsAsync()).Any())
        throw new InvalidOperationException("Apply migrations explicitly before seeding. Back up existing databases first.");
    bool added=await scope.ServiceProvider.GetRequiredService<DemoSeedService>().RunAsync();
    Console.WriteLine(added?"Demo data created. See docs/DEMO.md for fake account names.":"Demo data already exists; no changes made.");
    return;
}
app.Run();

public partial class Program { }
