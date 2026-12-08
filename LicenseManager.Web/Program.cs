using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using LicenseManager.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Sukuriame kelią iki duomenų bazės failo (SQLite duomenų bazės failas licensemanager.db).
string databasePath = Path.Combine(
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
builder.Services.AddSingleton<CurrencyCatalog>();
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
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = uploadLimit + 1024 * 1024);

var app = builder.Build();

app.UseRequestLocalization("en-GB"); // Consistent English UI and number formatting; stored UTC values are unchanged.


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // Nustato, kas yra prisijungęs
app.UseAuthorization(); // Tikrina, kokius veiksmus gali atlikti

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

app.Run();

public partial class Program { }
