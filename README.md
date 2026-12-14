# CreatorVault

## Dabartinė versija: UX / medija / ECB kainodara

Automatic naudoja browser regioninę laiko juostą prieš kalbos fallback: en-GB + Europe/Vilnius → EUR. Rankiniai pasirinkimai ir pilnas cart nekinta. Valiutos rodyklei palikta vietos. Naujausia patikra192/192; Roslyn5485/4325;152runtime.

English MVC UI, cover/gallery draft/publish, searchable Admin product controls ir EUR-base automatic USD/GBP su manual overrides/unavailable. Build0/0;184/184;Roslyn5470/4313;152 runtime actions. Tikslūs veiksmai ir ribos [FINAL_REPORT](docs/FINAL_REPORT.md), [DEMO](docs/DEMO.md), [STATUS](docs/STATUS.md). Sprendimai D035–D037 pakeičia senus no-FX / cover / visible simulation notice apribojimus. Mokėjimas techniškai tebėra imituotas, be realaus provider ar kortelių.

Public media: `%LOCALAPPDATA%/CreatorVault/PublicMedia` arba `PublicMedia:RootPath`, už repo ir atskirai nuo PrivateStorage. Admin `/admin/products/{id}/media`; public `/media/{id}` tik published/available. Images10MB/GIF20MB/video100MB,10gallery items, metadata/alt ir accessible reorder. Video be transcoding, codec support priklauso nuo naršyklės; default generic poster.

Frankfurter v2 ECB: `/admin/exchange-rates` → Refresh; `ExchangeRates:RefreshEnabled=true`, `RefreshMinutes=360`, `MaximumAgeDays=7` (`ExchangeRates__...` env). Testing worker išjungtas. Persist last successful source/date/retrieval, HTTP15s timeout; be current rates Auto unavailable, manual kainos veikia. Seni missing liko unavailable. Naujas product/bundle/renewal target gali būti Auto; manual laimi; 0/free nėra missing. Historical orders/renewals/report ISO sums nekinta.

Šio pavedimo migration backup atskirai patikrinta `verified-20261214T132034783218Z.db`, po taikymo41 senų business lentelių old-column hashes sutampa. Naujoms migracijoms visada pakartoti backup procedūrą; ankstesnės kopijos nėra naujų duomenų backup.

## Ankstesnė versija (istorija)

## 2026-12-14 licencijų valdymas

Dabartinis build 0 errors/warnings, testai 154/154; Roslyn: 5004 kvalifikuojamos eilutės / 3934 be brace-only (bazė 4053). Aktualios funkcijos ir tikslūs veiksmai FINAL_REPORT / DEMO. UI English, UTC, graphite/violet. Stale moderation tikrina matytą Revision, ne vien DB concurrency.

- Admin `/admin/renewal-offers`: named plan / benefit / separate currency prices / archive / audit. Customer `/Licenses` → Renew / add downloads, review → unpaid order → simulated pay. `/licenses/{id}/renewals` owner history / filters. Limit didinamas, Count/Key nekeičiami, nėra papildomos licencijos; coupons netaikomi.
- `/admin/license-imports/sample` ir `/admin/license-imports/upload`: UTF-8 CSV, iki 1 MB / 100 eilučių, peržiūra 30 min. / explicit confirmation / idempotent atomic grants. Formatas ir overrides Upload help / DEMO. No auto accounts / raw-file retention.
- `/admin/license-lifecycle`: expiry7/30days /expired /exhausted / filters, Run reminder check. Worker default išjungtas. Konfigūravimas per User Secrets/env: `Reminders:Enabled=true`, `Reminders:IntervalMinutes=60` (1..1440). PowerShell env `$env:Reminders__Enabled='true'`, `$env:Reminders__IntervalMinutes='60'` prieš serverį; Testing aplinkoje worker neįjungiamas. Processing tiesiogiai testuojamas TimeProvider, jokių email / external scheduler. Batch 200 / persisted cursor.
- `/settings/api-keys`: Rotate key, same/reduced scopes, immediate/15/60min, same expiry, one-time secret; Revoke all aiškiai patvirtinamas. Audit tik safe metadata.

Naujos migracijos taikomos pagal žemiau esančią backup procedūrą, **backup ir EF atskiros komandos**, tik po verified exit0. Šio pavedimo before kopija `verified-20261214T003748085897Z.db`, 33 senų lentelių kontrolinės sumos po migration sutampa. Senesnis C incidentas žemiau dokumentuojamas kaip istorija, ne šio pavedimo rezultatas. Istorinės neatpažįstamo plano licencijos nėra spėjimu perjungiamos į naują planą — kontaktuoti support.


.NET 10 MVC / Razor, EF Core SQLite ir Identity skaitmeninių produktų parduotuvė. UI anglų kalba, tamsus graphite / violet dizainas. EUR yra bazinė kainų valiuta; USD/GBP turi Automatic conversion, Manual price arba Unavailable režimą. Mokėjimas imituojamas; kvota skaičiuoja failo perdavimo pradžias, ne patvirtintus pilnus atsisiuntimus.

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

`/admin/dashboard`, `/admin/reports`, `/admin/reports/export`: UTC `[From,To)`, iki 366 dienų, tik Admin. Pardavimo sumos Paid Product purchases ir License renewals, atskirai pagal istorinę valiutą; grants nėra pardavimai. CSV turi minor units, precision ir apsaugą nuo formula injection. Daugiausia 100 populiarių produkto / pavadinimo / valiutos grupių. Rinkinių komponentų sumos paskirstomos tiksliai, užsakymo nuolaida rodoma atskirai.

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
