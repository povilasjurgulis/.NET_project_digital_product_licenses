# CreatorVault

.NET 10 MVC / Razor, EF Core SQLite ir Identity skaitmeninių produktų parduotuvė. UI anglų kalba, tamsus graphite / violet dizainas. Kainos EUR / USD / GBP įvedamos atskirai, ne konvertuojamos. Mokėjimas imituojamas; kvota skaičiuoja failo perdavimo pradžias, ne patvirtintus pilnus atsisiuntimus.

## Paleidimas

Reikia .NET 10 SDK ir EF CLI (`dotnet tool install --global dotnet-ef --version 10.0.14`, jei dar nėra). Iš repo šaknies:

```powershell
dotnet restore .\LicenseManager.Web\LicenseManager.Web.csproj
dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj
dotnet test .\Tests\LicenseManager.Tests.csproj
dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --launch-profile https
```

Adresai: `https://localhost:7001/Products`, HTTP profilis `http://localhost:5232/Products`. Vietinį HTTPS sertifikatą patikėkite tik įprastu .NET development būdu, jei jo reikia. Šakninis Practice.csproj yra atskiras konsolinis prototipas.

## SQLite ir privatūs failai

Numatyta DB `LicenseManager.Web/licenseManager.db`; `Database:Path` leidžia pasirinkti kitą, pvz. laikiną demo DB. Nėra automatinių migracijų paleidžiant serverį ar seed. Netrinkite DB, istorinių migracijų ar DataProtection raktų. ZIP saugomi už programos katalogo: pagal nutylėjimą `%LOCALAPPDATA%/CreatorVault/PrivateStorage`; `FileStorage:RootPath` keičiamas konfigūracija. `wwwroot` skirtas tik viešiems assets.

Prieš **esamos** DB migraciją sustabdykite jos Web serverį ir atskirai patikrinkite kopiją:

```powershell
python .\tools\backup-database.py .\LicenseManager.Web\licenseManager.db
```

Tik sėkmingai baigus (exit 0, Verified) atskira komanda:

```powershell
Push-Location .\LicenseManager.Web
dotnet ef database update
Pop-Location
```

Python įrankis SQLite backup API kopiją ir SHA-256 manifestą palieka už Git, TEMP kataloge. Jis netaiko migracijų ir neatstato DB. Niekada neleiskite EF komandos automatiškai po nesėkmingos kopijos. Šio C vykdymo procedūros incidentas, po-migravimo kopija ir jos ribos aiškiai užfiksuoti STATUS / FINAL_REPORT.

## Paskyros ir demo

Įprasta registracija `/Identity/Account/Register`, prisijungimas `/Identity/Account/Login`. Savo Admin priskyrimui Development aplinkoje naudokite User Secrets `AdminSetup:Email` ir `dotnet run --project LicenseManager.Web -- --assign-admin`; tik esamai paskyrai. Slaptažodžių repozitorijoje nėra.

Atkuriamas izoliuotas demo ir 7 min. scenarijus — [docs/DEMO.md](docs/DEMO.md). `--seed-demo` veikia tik Development ir tik po aiškių migracijų. UserManager sukuria 3 netikras paskyras, 12 produktų ir tikrus mažus privačius ZIP; pakartojimas neperrašo slaptažodžių ar vartotojo įrašų. `Demo:Password` perduodamas env / User Secrets, ne failu į Git.

## API ir ataskaitos

Raktai `/settings/api-keys`, pilna paslaptis rodoma vieną kartą. Header `Authorization: Bearer ...`; scopes `orders:read`, `licenses:read`, `licenses:validate`. Cookie negali pakeisti API rakto. Pavyzdžiai [docs/integration.http](docs/integration.http), naudokite savo laikinus kintamuosius ir necommitinkite paslapčių.

`/admin/dashboard`, `/admin/reports`, `/admin/reports/export`: UTC `[From,To)`, iki 366 dienų, tik Admin. Pardavimo sumos tik Paid Purchase, atskirai pagal istorinę valiutą; grants nėra pardavimai. CSV turi minor units, precision ir apsaugą nuo formula injection. Daugiausia 100 populiarių produkto / pavadinimo / valiutos grupių. Rinkinių komponentų sumos paskirstomos tiksliai, užsakymo nuolaida rodoma atskirai.

## Atkuriamos patikros

```powershell
dotnet test .\Tests\LicenseManager.Tests.csproj
$env:EXPORT_ENDPOINTS='1'
dotnet test .\Tests\LicenseManager.Tests.csproj --filter FullyQualifiedName~EndpointInventoryTests
Remove-Item Env:EXPORT_ENDPOINTS
python .\tools\compare-endpoints.py
dotnet run --project .\tools\Measure -- .
```

Endpointų eksportas tik testuose, ne viešas diagnostinis URL. Roslyn naudoja SDK pateikiamas bibliotekas, papildomo NuGet paketo nereikia. Metodika / reali apimtis [docs/FINAL_REPORT.md](docs/FINAL_REPORT.md). Tests / migrations / console / tools / UI neįtraukiami į Core/Web tikslą; 5001 eilutė nėra pažadama pakeičiant formatavimą.

## Ribos

Imituotas mokėjimas, jokių tikrų kortelių. API license validate yra serverio būsenos / kvotos patikra, ne offline DRM. Rate limiter proceso atmintyje (60/min vienam account; viešas catalog vienam network address), ne distributed. SQLite / vietinė private storage skirta vienam serveriui. HTTPS ir production secrets / backup / deployment konfigūracija prižiūrima atskirai. C nekeičia ankstesnių upload → draft → publish, owner, CSRF, mokėjimo idempotency ir atominės kvotos taisyklių.
