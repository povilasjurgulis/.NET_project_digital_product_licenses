# C bloko faktinė ataskaita

2026-12-08, Europe/Vilnius. Pradinis HEAD `b9ce6fb`, šaka nekeista, pradinis Git medis švarus, SDK 10.0.401. Naudotojo A / B ir English UI išsaugoti. Jokių commit / push / merge. **C funkcinė apimtis įgyvendinta; 5001 C# eilučių apimties kriterijus nepasiektas.** Žemiau atskirai pažymėtas duomenų kopijos procedūros incidentas.

## Veikiantys pakeitimai

- Currency select tik Store / produkto / rinkinio / Cart / Checkout puslapiuose, ne `/`. Pasirinkimas automatiškai siunčia esamą CSRF POST. Nėra matomo Set currency mygtuko; be JS tik noscript Apply currency. Rodomos DB nustatytos USD kainos arba tiksli unavailable priežastis, ne pervadinta EUR suma. Atmestas switch išlaiko ankstesnę cart valiutą. Range decimal ribos nuskaitytos invariant culture, nepriklausomai nuo OS lokalės.
- `/settings/api-keys`: owner metadata paieška / status filtrai / po 20, kurti ir revoke su CSRF, vardas / scopes / UTC expiry / last-used / revoked, pilnas 32 baitų secret tik viename no-store kūrimo atsakyme, DB tik SHA-256 ir prefix. Atskira ApiKey schema / policies, ne cookie-only. Viešas catalog ir savininko orders / licenses / minimal validate, ribotas puslapiavimas, ProblemDetails 401 / 403 / 404 / 429. 60/min savininkui per visus raktus; catalog pagal remote address, proceso atmintyje. Pinigai amountMinor / currency / precision, laikas UTC su Z.
- `/admin/dashboard`, `/admin/reports`, `/admin/reports/export`: parametrizuoti SQLite INTEGER agregatai, tikros lentelės, UTC `[From,To)` iki 366 dienų, vardinis product / order status filtras, Paid Purchase sumos pagal istorinę valiutą, licencijų būsenos, transfer starts / denials / priežastys, open support, top 100 produktų grupių. Vienas ReportService HTML / UTF-8 CSV su formula injection / quotes / newline apsauga. Esamas nekintamas Audit panaudotas, ne dubliuotas.
- `--seed-demo` tik Development, aiški CLI, jokio startup seed / automatinės migracijos. UserManager / RoleManager, slaptažodis env / Secrets, idempotentinis marker ir vardų kolizijos apsauga, 12 naujų demo produktų / 3 kategorijos / planas, 3 fake paskyros, 13 tikrų private sample ZIP (2 pirmo produkto versijos, 1 draft), 2 kuponai, order / license / support / review / notification būsenos ir demo bundle. Vienas DB sandoris, failai pašalinami jei seed žlunga.
- Sąlyginis plano papildymas — `/bundles` ir `/admin/bundles`: audituotas create / edit / archive / restore, 2–20 vardinių produktų, atskiros valiutų kainos, tikra cart / checkout / payment integracija. Tikslus centų paskirstymas 1001 → 501 + 500, jokių tylių overlap pardavimų. Užsakymo rinkinio / komponentų / plano kopijos, viena licencija komponentui, tas pats coupon / payment / notification sandoris, replay neliečia naujo cart. Edit nekeičia senų order.
- English navigation / primary actions / empty states / keyboard focus / mobile, tamsi graphite / violet išliko. Account meniu API keys; Store antrinė Browse bundles; Admin Dashboard & reports ir Bundles. My Library tiesioginis Download ZIP ir upload → draft → publish išsaugoti.

Pagrindiniai failai: `ApiKeyService`, `ApiKeyAuthentication`, `IntegrationService` / `IntegrationController`; `ReportService` / Admin `ReportsController`; `DemoSeedService`; `BundleService`, abiejų sričių `BundlesController`, Core `Bundle`, `OrderItem` kopijos ir esamos `PricingService` / `PurchaseService` / `CartService`. Razor / CSS / JS integruoti į esamus layout; nėra naujo frontend framework ar mokamos priklausomybės. Sprendimų kontraktai D025–D029.

## Realiai atliktos patikros

| Patikra | Rezultatas |
|---|---|
| `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj` | Exit 0, 0 errors / warnings; restore up-to-date |
| `dotnet test .\Tests\LicenseManager.Tests.csproj` | **135/135**, 0 skipped; 124 pradinių + 11 naujų atvejų |
| Paskutinės tik tekstinės filtered empty-state pataisos build / IntegrationApiTests | Build 0 errors / warnings, **3/3** |
| `dotnet ef migrations has-pending-model-changes --no-build` iš Web | Nėra pending model changes |
| Runtime metadata export / compare | 118 įrašų; 92/92 planuotų funkcijų su 4 dokumentuotais MVC route atitikmenimis; literal path skirtumai žemiau |
| Roslyn matavimas | Atkuriamas tools/Measure, JSON per failą docs/code-metrics.json; tikras rezultatas žemiau |
| Dev CLI naujoje TEMP DB | `data created` → `already exists; no changes made`; tikri ZIP, verified backup tool integrity/FK / visų lentelių hash sutampa |
| `git diff --check` | Jokių whitespace klaidų; core.autocrlf įspėjimai apie LF/CRLF nėra build klaidos |

Nauji testai: StorefrontUx currency Home / USD / page consistency; IntegrationApi (3) vienkartinis secret / hash / scopes / owner / cookie-only / CSRF / revoke / expiry / blocked / rate across keys / minimal foreign validate / UTC-money / 404 / filters; Reports (2) žinomos EUR 901 ir USD 1200 minor net sumos, grants, datos ties riba, tuščias intervalas, Admin HTML/CSV, formula escape; DemoSeed (1) Development guard / pakartojimas / fake users / ZIP hash; Bundles (4) tikslūs centai / kuponas / kopijos / licenses / replay / overlap / missing currency / changed-review / rollback su tikru SQLite trigger / auth / CSRF.

Išlaikytos ankstesnės owner / CSRF / pirkimo pay-pay / pay-cancel / kupono paskutinio use / reset concurrency / dviejų nepriklausomų DbContext paskutinė download kvota / ticket replay / missing ZIP / suspended / expired / blocked regresijos. Testai naudoja tik TEMP SQLite / private storage ir fake users; vietinė development DB nenaudojama WAF fixture.

**Atlikta tikra Edge, ne vien HTTP testai:** visas katalogas → cart → TEN / USD10 → 93.60 EUR ir 120.00 USD → unpaid → Paid → Library ZIP SHA-256 → limitas → reset request → du Admin unread markers / reply → approval / privati audit reason → customer notification → naujas ZIP. Atskirai bundle 10.01 → 9.01 EUR su coupon, 2 komponentų licencijos, API key once / cookie-only 401 / revoke, CSV Admin, tikslūs report 102.61 EUR / 120.00 USD agregatai. Home nėra currency, USD auto-submit, atmestas GBP switch, istorinis EUR nekinta. Desktop 1440×1000 / mobile 390×844, native select ArrowDown submit, Account Enter / ArrowDown, nėra overflow / JS klaidų. Screenshots peržiūrėti.

Pilnas script / artefaktai: `C:\Users\povil\AppData\Local\Temp\CreatorVault-block-c-browser-d0351eff64a545bebdf5c120b6eca3df`. Po paskutinio key filtrų UI papildymo atskiras native mobile / keyboard check `FINAL_API_FILTER_UI_OK`, vardas / Active / Revoked, Enter, no overflow / JS errors: `C:\Users\povil\AppData\Local\Temp\CreatorVault-c-final-ui-d5c6a3dec0a249eca66f57fbe0630135`. Tik po jo pataisytas tuščio filtruoto sąrašo tekstas, papildomai build / 3 API tests; layout ir logika nepasikeitė. Visi savo localhost serveriai sustabdyti. Pirmas browser helper neteisingai tikėjosi GBP po teisingai atmesto switch; helper pataisytas, pilnas scenarijus pakartotas nuo naujos DB. CLI sandbox EventLog Access denied įveiktas oficialiu require_escalated mechanizmu; OS saugumas nekeistas.

## Schema, duomenys ir procedūros incidentas

Dvi **naujos** migracijos: `20261208193720_AddApiKeys`, `20261208194634_AddDemoAndBundles`. Tik naujos lentelės / indeksai ir nullable OrderItems kopijų stulpeliai; senų business rows UPDATE / DELETE nėra. Ankstesnės taikytos migracijos neperrašytos, private ZIP / DataProtection raktai neliesti. Tik paties šio vykdymo nauja, tuščia ir dar netaikyta AddDemoSeedMarker migracija pašalinta prieš sukuriant teisingą AddDemoAndBundles.

**Mano vykdymo klaida:** relevant server nebuvimas patikrintas ir PID 23608 sustabdytas build pradžioje, tačiau prieš C migraciją Python backup turėjo neteisingą dvigubą Web kelią. Backup nepavyko, o shell vis tiek paleido sekančią EF komandą. Todėl negalima teigti, kad šios C migracijos pritaikytos po naujos patikrintos prieš-C kopijos — jos jau pritaikytos. Naudotojas apie tai informuotas darbo metu. Atgalinės migracijos / restore / realių duomenų perrašymo nedariau.

Iškart sukurta patikrinta **po-migravimo** SQLite backup API kopija: `%TEMP%\LicenseManager.Practice-backups\after-block-c-20261208T195054Z.db`. 33 business lentelių source / copy eilučių ir stulpelių SHA-256 sutampa, integrity_check ir foreign_key_check OK. Tai ne prieš-C palyginimas. Ankstesnė prieš-UX kopija yra senesnis istorinis atkūrimo taškas, ne šio pavedimo before kopija. Nėra įrodymo palyginti būtent visų dabartinių prieš-C eilučių hash; papildomų schema-only pakeitimų poveikis senoms eilutėms pagrįstas migracijų SQL. Pridėtas atskiras `tools/backup-database.py`, pats niekada nekviečiantis EF; jo tikras veikimas patikrintas izoliuoto demo kopijoje. README migraciją ir backup nurodo atskiromis komandomis, tik po exit 0.

## Tikri endpointai ir plano skirtumai

`actual-endpoints.csv` eksportuotas iš IActionDescriptorCollectionProvider: **52 GET, 62 POST, 1 HEAD, 3 Home ANY = 118**. CSV turi controller/action, rolę / scope policy / authentication scheme / CSRF. API validate POST vienintelė sąmoninga API header autentifikavimo CSRF išimtis. Public API catalog be rakto. Admin paveldėta rolė tikrinama testu. Identity Razor Pages, static assets ir MVC conventional alternatyvos neskaičiuojamos kaip atskiros šimtų funkcijų eilutės.

`python tools/compare-endpoints.py`: **92 suplanuotos funkcijos turi atitikmenis**, o ne visi 92 literal route yra identiški. 4 išsaugoti seniau veikę MVC adresai:

| Plane | Realus kelias |
|---|---|
| GET /orders/{orderId:int} | GET /Orders/Details/{id} |
| POST /orders/{orderId:int}/simulate-payment | POST /Orders/Pay/{id} |
| POST /orders/{orderId:int}/cancel | POST /Orders/Cancel/{id} |
| GET /licenses/{licenseId:int} | GET /Licenses/Details/{id} |

Likę skirtumai — raidžių casing ir parametro vardai. Tai dokumentuotas route mapping, ne nauji dubliuoti alias endpointai. CSV `endpoint-comparison.csv` turi visus 92 individualius rezultatus; literal planas paliktas planu. `additional-endpoints.json` atskiria 26 papildomus įrašus: bundles 10; Home ANY 3; HEAD 1; esamus UX activity / currency / cart clear / choices / customer create / review detail / Admin download history / coupon form GET / single-product checkout veiksmus. Functional missing: 0 pagal šį inventorių. Inventoriaus atitikmuo pats savaime nėra UI / verslo testavimo įrodymas — tam atskiros patikros aukščiau.

## C# metodika ir faktinė apimtis

`dotnet run --project tools/Measure -- .` naudoja SDK Roslyn syntax trivia, ne `//` regex: string literal viduje esantys // nėra pašalinami. Physical iš File.ReadAllLines; NonEmpty prieš comments; Code po tikrų komentarų išvalymo išlaikant eilučių ribas. Atskirai grynos { } ; eilutės. Ne C# Razor / CSS / JS į skaičių nepatenka. bin / obj / .git / tools ignoruojami; Tests / Migrations / snapshot / console pateikiami atskirai, į tikslą neįtraukti.

| Grupė (visi failai, dar prieš konservatyvias išimtis) | Failai | Physical | Nonempty | Code | Be brace-only |
|---|---:|---:|---:|---:|---:|
| Core | 19 | 623 | 557 | 543 | 397 |
| Web | 87 | 3991 | 3679 | 3635 | 2872 |
| Tests | 25 | 2497 | 2323 | 2283 | 1914 |
| Migrations | 35 | 18658 | 14336 | 14246 | 13240 |
| Console | 1 | 128 | 111 | 109 | 65 |

Įtraukti 101 Core / Web failas, 4514 physical, 4144 nonempty, 4087 code. Konservatyviai išimti 3 Identity account adapteriai (77 code), senas CheckoutViewModel (8 code) ir MVC ErrorViewModel template (6 code). Žinomi tik suderinamumui / tests / console palikti GetCheckoutAsync / CreateOrderAsync interface+implementation bei License ID constructor dar atima 34 code. Tai nėra automatinis visos programos dinaminės aprėpties įrodymas; konkrečios išimtys aiškiai įrašytos tool ir JSON.

**Aktyvus konservatyvus rezultatas: 4053 code, 3178 be brace-only. 5001 tikslas nepasiektas, trūksta 948 net ir skaičiuojant naudojamas DTO / formų validacijos eilutes.** Jokių skliaustų dauginimo, tuščių paslaugų ar nenaudojamų property tam nepridėta. DTO/form/record syntax dalis 414 code jau yra šių grupių viduje, jos antrą kartą nesumuoti.

| Pagrindinis failo vaidmuo | Failai | Used code | Used be brace-only |
|---|---:|---:|---:|
| Composition | 1 | 128 | 116 |
| Domain | 19 | 522 | 384 |
| HTTP adapters | 30 | 826 | 644 |
| Persistence | 2 | 214 | 192 |
| Services | 34 | 2001 | 1566 |
| UI models / DTO | 15 | 362 | 276 |

Jei vertinimui absoliučiai būtina 5001, dabartinė versija šio kriterijaus neatitinka net po viso numatyto rinkinių modulio. Prasmingi **būsimo atskiro pavedimo**, ne šio C neišspręstų suplanuotų endpointų pavyzdžiai: audituojamas API key rotation su seno rakto pereinamuoju galiojimu ir revoke-all; dieninės per-currency ataskaitų laiko eilutės ir atskiras ribotas order-row eksportas; rinkinio turimų komponentų perspėjimas klientui ir aiški upgrade kainodaros politika. Jų taisyklės turi būti sutartos, o ne išgalvotos tik LOC ribai. Esamų planuotų taisyklių nepakeičiau tokiais papildymais.

<details>
<summary>Core / Web matavimas per failą (pilna mašininė išvestis code-metrics.json)</summary>

| Failas | Physical | Nonempty | Code | Compatibility | Used code | Used be brace-only |
|---|---:|---:|---:|---:|---:|---:|
| LicenseManager.Core/ApiKey.cs | 13 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Core/AuditEntry.cs | 20 | 20 | 20 | 0 | 20 | 16 |
| LicenseManager.Core/Bundle.cs | 29 | 29 | 29 | 0 | 29 | 21 |
| LicenseManager.Core/Category.cs | 7 | 7 | 7 | 0 | 7 | 5 |
| LicenseManager.Core/Commerce.cs | 48 | 45 | 45 | 0 | 45 | 35 |
| LicenseManager.Core/DemoSeedRun.cs | 5 | 5 | 5 | 0 | 5 | 3 |
| LicenseManager.Core/DownloadAttempt.cs | 18 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Core/DownloadTicket.cs | 13 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Core/License.cs | 148 | 121 | 115 | 21 | 94 | 62 |
| LicenseManager.Core/LicensePlan.cs | 9 | 9 | 9 | 0 | 9 | 7 |
| LicenseManager.Core/Notification.cs | 11 | 11 | 11 | 0 | 11 | 9 |
| LicenseManager.Core/Order.cs | 92 | 75 | 72 | 0 | 72 | 48 |
| LicenseManager.Core/OrderItem.cs | 61 | 53 | 49 | 0 | 49 | 37 |
| LicenseManager.Core/OrderPaymentStatus.cs | 6 | 6 | 6 | 0 | 6 | 4 |
| LicenseManager.Core/Product.cs | 63 | 54 | 54 | 0 | 54 | 36 |
| LicenseManager.Core/ProductRelease.cs | 17 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Core/Review.cs | 17 | 17 | 17 | 0 | 17 | 15 |
| LicenseManager.Core/StorefrontUx.cs | 15 | 15 | 14 | 0 | 14 | 10 |
| LicenseManager.Core/Support.cs | 31 | 31 | 31 | 0 | 31 | 27 |
| LicenseManager.Web/Areas/Admin/Controllers/ActivityController.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Areas/Admin/Controllers/AdminController.cs | 24 | 22 | 22 | 0 | 22 | 18 |
| LicenseManager.Web/Areas/Admin/Controllers/AuditController.cs | 18 | 16 | 16 | 0 | 16 | 12 |
| LicenseManager.Web/Areas/Admin/Controllers/BundlesController.cs | 30 | 29 | 29 | 0 | 29 | 25 |
| LicenseManager.Web/Areas/Admin/Controllers/CategoriesController.cs | 18 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Web/Areas/Admin/Controllers/CouponsController.cs | 37 | 35 | 35 | 0 | 35 | 27 |
| LicenseManager.Web/Areas/Admin/Controllers/CustomersController.cs | 20 | 18 | 18 | 0 | 18 | 14 |
| LicenseManager.Web/Areas/Admin/Controllers/DownloadsController.cs | 11 | 9 | 9 | 0 | 9 | 7 |
| LicenseManager.Web/Areas/Admin/Controllers/LicensePlansController.cs | 14 | 12 | 12 | 0 | 12 | 10 |
| LicenseManager.Web/Areas/Admin/Controllers/LicensesController.cs | 36 | 34 | 34 | 0 | 34 | 26 |
| LicenseManager.Web/Areas/Admin/Controllers/OptionsController.cs | 16 | 14 | 14 | 0 | 14 | 10 |
| LicenseManager.Web/Areas/Admin/Controllers/ProductsController.cs | 52 | 48 | 48 | 0 | 48 | 36 |
| LicenseManager.Web/Areas/Admin/Controllers/ReleasesController.cs | 50 | 47 | 47 | 0 | 47 | 35 |
| LicenseManager.Web/Areas/Admin/Controllers/ReportsController.cs | 21 | 20 | 20 | 0 | 20 | 16 |
| LicenseManager.Web/Areas/Admin/Controllers/ReviewsController.cs | 16 | 14 | 14 | 0 | 14 | 12 |
| LicenseManager.Web/Areas/Admin/Controllers/SupportController.cs | 24 | 22 | 22 | 0 | 22 | 18 |
| LicenseManager.Web/Areas/Identity/Pages/Account/Login.cshtml.cs | 32 | 30 | 30 | 0 | 30 | 24 |
| LicenseManager.Web/Areas/Identity/Pages/Account/Logout.cshtml.cs | 14 | 12 | 12 | 0 | 12 | 8 |
| LicenseManager.Web/Areas/Identity/Pages/Account/Register.cshtml.cs | 37 | 35 | 35 | 0 | 35 | 27 |
| LicenseManager.Web/Controllers/ApiKeysController.cs | 26 | 24 | 24 | 0 | 24 | 19 |
| LicenseManager.Web/Controllers/BundlesController.cs | 24 | 23 | 23 | 0 | 23 | 19 |
| LicenseManager.Web/Controllers/CartController.cs | 66 | 64 | 64 | 0 | 64 | 50 |
| LicenseManager.Web/Controllers/CurrencyController.cs | 23 | 21 | 21 | 0 | 21 | 15 |
| LicenseManager.Web/Controllers/DownloadsController.cs | 42 | 40 | 40 | 0 | 40 | 34 |
| LicenseManager.Web/Controllers/HomeController.cs | 24 | 20 | 20 | 0 | 20 | 12 |
| LicenseManager.Web/Controllers/IntegrationController.cs | 27 | 25 | 25 | 0 | 25 | 21 |
| LicenseManager.Web/Controllers/LicensesController.cs | 30 | 27 | 27 | 0 | 27 | 21 |
| LicenseManager.Web/Controllers/NotificationsController.cs | 18 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Web/Controllers/OrdersController.cs | 89 | 79 | 79 | 0 | 79 | 59 |
| LicenseManager.Web/Controllers/ProductsController.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Controllers/ReleasesController.cs | 16 | 14 | 14 | 0 | 14 | 10 |
| LicenseManager.Web/Controllers/ReviewsController.cs | 33 | 31 | 31 | 0 | 31 | 25 |
| LicenseManager.Web/Controllers/SupportController.cs | 54 | 52 | 52 | 0 | 52 | 39 |
| LicenseManager.Web/Data/AdminSetup.cs | 61 | 49 | 47 | 0 | 47 | 33 |
| LicenseManager.Web/Data/AppDbContext.cs | 195 | 179 | 167 | 0 | 167 | 159 |
| LicenseManager.Web/Models/ErrorViewModel.cs | 8 | 6 | 6 | 0 | 6 | 4 |
| LicenseManager.Web/Program.cs | 160 | 136 | 128 | 0 | 128 | 116 |
| LicenseManager.Web/Services/AccountAccess.cs | 41 | 39 | 38 | 0 | 38 | 26 |
| LicenseManager.Web/Services/AdminActivityService.cs | 29 | 27 | 26 | 0 | 26 | 22 |
| LicenseManager.Web/Services/ApiKeyAuthentication.cs | 31 | 29 | 29 | 0 | 29 | 23 |
| LicenseManager.Web/Services/ApiKeyService.cs | 66 | 64 | 64 | 0 | 64 | 49 |
| LicenseManager.Web/Services/AuditReader.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Services/AuditService.cs | 23 | 20 | 19 | 0 | 19 | 13 |
| LicenseManager.Web/Services/BundleService.cs | 104 | 102 | 101 | 0 | 101 | 80 |
| LicenseManager.Web/Services/CartService.cs | 61 | 59 | 59 | 0 | 59 | 47 |
| LicenseManager.Web/Services/CatalogService.cs | 29 | 26 | 26 | 0 | 26 | 20 |
| LicenseManager.Web/Services/CategoryService.cs | 36 | 33 | 33 | 0 | 33 | 27 |
| LicenseManager.Web/Services/CheckoutReviewService.cs | 24 | 22 | 22 | 0 | 22 | 16 |
| LicenseManager.Web/Services/CouponService.cs | 121 | 117 | 117 | 0 | 117 | 95 |
| LicenseManager.Web/Services/CurrencyCatalog.cs | 36 | 33 | 33 | 0 | 33 | 23 |
| LicenseManager.Web/Services/CurrencySelection.cs | 17 | 15 | 15 | 0 | 15 | 11 |
| LicenseManager.Web/Services/CustomerService.cs | 76 | 72 | 72 | 0 | 72 | 58 |
| LicenseManager.Web/Services/DemoSeedService.cs | 84 | 82 | 80 | 0 | 80 | 68 |
| LicenseManager.Web/Services/DownloadEligibility.cs | 17 | 15 | 15 | 0 | 15 | 11 |
| LicenseManager.Web/Services/DownloadService.cs | 128 | 119 | 117 | 0 | 117 | 97 |
| LicenseManager.Web/Services/IntegrationService.cs | 48 | 46 | 46 | 0 | 46 | 34 |
| LicenseManager.Web/Services/IPurchaseService.cs | 23 | 15 | 14 | 2 | 12 | 10 |
| LicenseManager.Web/Services/LibraryService.cs | 52 | 48 | 47 | 0 | 47 | 35 |
| LicenseManager.Web/Services/LicenseAdminService.cs | 104 | 102 | 101 | 0 | 101 | 79 |
| LicenseManager.Web/Services/LicensePlanService.cs | 41 | 39 | 39 | 0 | 39 | 29 |
| LicenseManager.Web/Services/LocalFileStorage.cs | 95 | 87 | 87 | 0 | 87 | 65 |
| LicenseManager.Web/Services/NamedChoicesService.cs | 18 | 16 | 15 | 0 | 15 | 13 |
| LicenseManager.Web/Services/NotificationService.cs | 48 | 45 | 43 | 0 | 43 | 33 |
| LicenseManager.Web/Services/PricingService.cs | 54 | 51 | 51 | 0 | 51 | 41 |
| LicenseManager.Web/Services/ProductAdminService.cs | 99 | 90 | 90 | 0 | 90 | 68 |
| LicenseManager.Web/Services/PurchaseOutcome.cs | 14 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Web/Services/PurchaseService.cs | 260 | 234 | 231 | 11 | 220 | 175 |
| LicenseManager.Web/Services/ReleaseService.cs | 81 | 77 | 77 | 0 | 77 | 57 |
| LicenseManager.Web/Services/ReportService.cs | 87 | 84 | 83 | 0 | 83 | 67 |
| LicenseManager.Web/Services/ReviewService.cs | 65 | 63 | 63 | 0 | 63 | 49 |
| LicenseManager.Web/Services/SupportService.cs | 133 | 131 | 131 | 0 | 131 | 101 |
| LicenseManager.Web/ViewModels/AdminActivityModels.cs | 4 | 4 | 4 | 0 | 4 | 4 |
| LicenseManager.Web/ViewModels/AdminLists.cs | 25 | 21 | 21 | 0 | 21 | 15 |
| LicenseManager.Web/ViewModels/CatalogModels.cs | 32 | 27 | 27 | 0 | 27 | 19 |
| LicenseManager.Web/ViewModels/CheckoutViewModel.cs | 9 | 9 | 8 | 0 | 8 | 6 |
| LicenseManager.Web/ViewModels/CouponModels.cs | 34 | 32 | 32 | 0 | 32 | 30 |
| LicenseManager.Web/ViewModels/CreateProductViewModel.cs | 24 | 23 | 23 | 0 | 23 | 19 |
| LicenseManager.Web/ViewModels/DownloadModels.cs | 45 | 41 | 41 | 0 | 41 | 29 |
| LicenseManager.Web/ViewModels/LicenseAdminModels.cs | 56 | 54 | 54 | 0 | 54 | 38 |
| LicenseManager.Web/ViewModels/MyLicenseViewModel.cs | 25 | 19 | 18 | 0 | 18 | 16 |
| LicenseManager.Web/ViewModels/OrderDetailsViewModel.cs | 34 | 26 | 24 | 0 | 24 | 20 |
| LicenseManager.Web/ViewModels/PurchaseListsViewModel.cs | 25 | 22 | 22 | 0 | 22 | 16 |
| LicenseManager.Web/ViewModels/ReleaseModels.cs | 35 | 29 | 29 | 0 | 29 | 21 |
| LicenseManager.Web/ViewModels/ReviewModels.cs | 21 | 19 | 19 | 0 | 19 | 13 |
| LicenseManager.Web/ViewModels/ShoppingModels.cs | 6 | 4 | 4 | 0 | 4 | 4 |
| LicenseManager.Web/ViewModels/SupportModels.cs | 39 | 36 | 36 | 0 | 36 | 26 |
| LicenseManager.Web/ViewModels/UiLabels.cs | 9 | 8 | 8 | 0 | 8 | 6 |

Included=false išimtys JSON; ši lentelė rodo ir tuos failus, todėl visų lentelės Used code aklai nesumuoti į tikslą.

</details>

## Neatlikta / ribos

- 5001 LOC kriterijus nepasiektas. Backup-before-C procedūra nesilaikyta, incidentas ir po-migravimo patikra aprašyti, nevadinami sėkminga before kopija.
- Nevykdyti production / proxy / multi-instance / apkrovos bandymai ar jūsų tikrų paskyrų rankinė peržiūra. Visi browser / test naudotojai fiktyvūs. HTTPS deploy / tikri payment / SMTP / offline DRM nepridėti.
- API rate limiting vieno proceso, fiksuotas langas; visos konfigūruojamos valiutos šiuo metu precision 2. Reports neturi grafiko; realios lentelės / CSV pilnos pagal aprašytą filtrų semantiką, top 100 nėra pilnas order-row eksportas.
- Perdavimų skaičius neįrodo pilno failo gavimo. Demo ZIP tik tekstiniai pavyzdžiai; įprastas Admin upload lieka Draft iki sąmoningo Publish.

## Naudotojo rankinė peržiūra (siūloma, ne priskirta atlikti jums)

Paleiskite `dotnet run --project .\LicenseManager.Web --launch-profile https`; įprastas adresas `https://localhost:7001`. Serveris, kuris prieš darbą laikė Web exe užrakintą, sustabdytas; testiniai serveriai irgi sustabdyti. Izoliuoto demo komandos / paskyros / 7 minučių eiga — DEMO.md.

1. `https://localhost:7001/` — currency select nėra. `/Products` pasirinkite USD: be Set currency paspaudimo rodomos Admin suvestos USD kainos arba Unavailable in USD. `/products/1` ir `/cart` ta pati valiuta; jei konkrečiam produktui kitos kainos trūksta, cart switch atmetamas su priežastimi.
2. `/cart` → coupon → `/checkout` → **Create unpaid order** → tikrame gautame `/Orders/Details/{id}` **Complete simulated payment** → `/Licenses` **Download ZIP**. Kainos / currency sutampa, failas tik Published, viewing nevalgo quota. Išnaudojus quota request reset → `/support/{id}`, Admin `/admin/support` → detail → Approve reset → kliento `/notifications` → Library → ZIP.
3. `/settings/api-keys` → Create API key, pasirinkite permissions / lifetime; secret parodytas vieną kartą. Grįžus Name / Status filtrai, Revoke. Naudokite integration.http tik savo laikinais raktais; be Authorization header 401, be scope 403, revoke / expiry 401. Secret nesidalinkite ekrane.
4. Admin `/admin/dashboard` → `/admin/reports`: UTC From / To exclusive, vardinis produktas / status, **Export CSV**. Palyginkite EUR ir USD atskiras sumas. Kito kliento / be Admin prisijungimo export neprieinamas.
5. Admin `/admin/bundles/create`: pasirinkite 2 produktus ir EUR / USD kainas, Save; `/bundles` → detail → Add bundle to cart. To paties produkto individualus add atmetamas. Apmokėkite; kiekvienas komponentas Library. Admin `/admin/bundles/{id}/edit` naujos kainos nekeičia seno order.
6. 390 px langas: Toggle navigation, Tab / Enter / ArrowDown Account / currency, Library Download ZIP, naujos formos / reports be horizontalaus puslapio perpildymo. UI English, UTC label ten, kur rodomi timestamp; date picker vaizdas gali sekti naršyklės / OS locale.

Siūlomas commit: **Sutvarkyti valiutos pasirinkimą ir įgyvendinti C bloko funkcijas**.
