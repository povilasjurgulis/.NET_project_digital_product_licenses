# Projekto būsena

## UI ir My Library atnaujinimas prieš B bloką — užbaigtas

2026-12-07 (Europe/Vilnius). Naujausi naudotojo kalbos reikalavimai pakeitė ankstesnį LT UI: visa statinė klientų / Admin / Identity UI, formų žymos, validacija ir programos pranešimai anglų kalba; en-GB skaičiai ir datos, UTC laiko žymos. Saugomi produktų / kategorijų / planų pavadinimai, aprašymai, release notes, naudotojų duomenys ir istorinis audito turinys neversti. Dokumentacija ir ataskaitos lieka lietuviškos. Blokas B nepradėtas.

Naudotojas patvirtino, kad ankstesnis dingęs atsisiuntimo mygtukas buvo nepaskelbto ZIP pasekmė. Upload → Draft → Publish palikta be automatinio publikavimo. Admin aiškiai rodo „Draft — not available to customers“ ir atskirą „Publish release“ veiksmą.

### Kas pakeista

- Navigacija: Store / My Library / Orders; klaviatūra ir paspaudimu atidaromas Account meniu su Download History / Account settings / Sign out. Admin įėjimas matomas tik rolei; grupuotas Admin sidebar, aktyvios sekcijos ir Back to Store. Esami maršrutai išlaikyti.
- My Library (/Licenses): kompaktiniai filtrai, kortelės su būsena, likusiais atsisiuntimais ir tiesioginiu POST Download ZIP; License details / Order details / View versions. Vieno puslapio paginacija nerodoma. Tuščia būsena veda į Store. Trumpas skaitiklio paaiškinimas, ilgesnis – išskleidžiamas.
- LibraryService pateikia tik savininko biblioteką ir detales, vienu ribotu grupavimo užklausos rezultatu randa naujausią Published versiją pagal esamą Id DESC taisyklę. Bendra DownloadEligibility naudojama ir UI prieinamumui, ir apsaugotam bilieto / perdavimo scenarijui; verslo taisyklių Razor nedubliuoja.
- Tas pats POST /licenses/{id}/download-tickets išlaiko antiforgery. Nepateikus releaseId naujausia Published versija parenkama serverio transakcijoje; pateikus konkretų ID išlieka versijų pasirinkimas. Nei bibliotekos peržiūra, nei filtravimas nekurtų bilieto ir nenaudotų kvotos. Išsaugoti savininko / Identity / statuso / expiry ir SQLite atominės kvotos patikrinimai; Admin rolė nesuteikia išimties svetimame kliento puslapyje.
- Sutrumpinti klientų ir Admin puslapiai; techniniai raktai, hash, release notes ir audito pokyčiai perkeliami į išskleidžiamas detales. Tamsus grafito / violetinis stilius išsaugotas, filtrai ir kortelės kompaktiškesni, matomas fokusas.
- Pagrindiniai Identity Login/Register/Logout išversti; paskyros nustatymai naudoja esamą anglišką Identity biblioteką. Naujo Identity scaffolding, frontend karkaso ar produkcinių paketų nepridėta.
- Naršyklė aptiko tuščio neprivalomo Changelog validacijos neatitikimą: nullable ViewModel leidžia tuščias release notes, kaip numato StringLength be Required ir esamas paslaugos coalesce. Taip pat sutvarkyti neprivalomi produkto Description / RequiredPlugins įvesties laukai; realūs Name / Price / Version / teisių tikrinimai išsaugoti. Pridėtos regresijos tuščioms reikšmėms ir angliškai decimal kainai.

Pagrindiniai failai: Services/LibraryService.cs, DownloadEligibility.cs, DownloadService.cs; Controllers/LicensesController.cs, DownloadsController.cs; ViewModels/MyLicenseViewModel.cs, DownloadModels.cs; Views/Licenses ir Shared; visi esami klientų / Admin / Identity šablonai, pranešimus grąžinančios paslaugos, wwwroot/css/site.css. Naujos regresijos Tests/LibraryTests.cs; atnaujinti esami UI / kultūros testai. AGENTS ir planavimo dokumentuose įtvirtinta anglų UI kalba.

### Atliktos patikros

- Izoliuotas Web build: **0 klaidų, 0 įspėjimų**. Komanda: `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj --artifacts-path <UI_ARTIFACTS> --no-restore`.
- Visas testų rinkinys: **88 praėjo, 0 nepraėjo, 0 praleista** (81 ankstesnis ir 7 Library atvejai). Komanda: `dotnet test .\Tests\LicenseManager.Tests.csproj --artifacts-path <UI_ARTIFACTS> --no-restore`; testiniam hostui `ASPNETCORE_TEST_CONTENTROOT_LICENSEMANAGER_WEB` nurodo šio repo Web katalogą.
- SQLite / HTTP: tiesioginis naujausias Published ZIP ir jo baitų sutapimas, ignoruojami naujesni draft / archived, tuščias Published sąrašas, nekintanti kvota peržiūrint, limitas, audituotas reset, suspend / expiry, svetimo naudotojo ir Admin savininko išimties nebuvimas, CSRF, bilieto replay / konkurencija / rollback ir ankstesnis imituotas pirkimas. `HasPendingModelChanges()` grąžino false.
- Edge 1440x1000 ir 390x844: angliška navigacija / Account settings, draft paaiškinimas, pirkimas, tiesioginis naujausio ZIP atsisiuntimas iš Library su SHA-256 sutapimu, limito istorija, Admin reset ir kitas perdavimas, filtrai / tuščia būsena, aktyvios Admin sekcijos, svetimos licencijos 404, mobilus meniu be horizontalaus perpildymo. Mobilus Tab pasiekia Download ZIP su matomu fokusu; Enter gauna tinkamą ZIP. Puslapio JS klaidų nenustatyta. Naudotos tik laikinos SQLite / saugyklos ir netikros paskyros.
- Runtime MVC inventorius tebėra 52 įrašai, eksportuotas į actual-endpoints.csv; naujų maršrutų neprireikė.
- Roslyn matavimas po UI: Core 423 fizinės / 348 kodo; Web be migracijų 2133 / 1850; iš viso 2556 / 2198, be vien skliaustų eilučių 1669. Tests 1564 / 1382; migracijos+snapshot 6450 / 4982 nepakito; console 128 / 109. Tai šaltinio matavimas su ankstesnėmis išimtimis, ne 5000+ naudojamo funkcionalumo teiginys.

`<UI_ARTIFACTS>` = `%TEMP%\CreatorVault-ui-artifacts-1d1712484c2042ae845e39dac52ef801`. Įprastas build pradžioje nepavyko, nes naudotojo paleistas LicenseManager.Web užrakino originalius bin exe / dll (MSB3027/MSB3021); tas procesas nestabdytas. Izoliuotam restore prireikė oficialaus tinklo leidimo. Tai aplinkos ribotumas, ne sėkminga įprasto build patikra. Jokie šio pavedimo testai nesikreipė į vietinės programos DB ar tikrą ZIP saugyklą.

Grafinės patikros scenarijai ir nuotraukos: `%TEMP%\CreatorVault-ui-browser-35c41d110fef4412acbbf472bcacdbe8` (library-desktop.png, library-mobile.png, library-mobile-keyboard.png, admin-draft-desktop.png, admin-audit-desktop.png). Visi šios užduoties testiniai serveriai sustabdyti. Vartotojo jau veikiantis procesas nepaliestas.

### Tiksli rankinė patikra

1. Savo terminale sustabdyk seną Web procesą (Ctrl+C), tada paleisk `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --launch-profile https`. Atidaryk terminale nurodytą adresą (pagal esamą profilį https://localhost:7001).
2. Su klientu atidaryk /Licenses (My Library). Naudok jau Published ZIP turintį pirkinį: Download ZIP turi veikti tiesiogiai kortelėje, o View versions – rodyti paskelbtų versijų sąrašą.
3. Persiųsk ZIP, patikrink failą ir likutį. Pasiekus limitą rodomas trumpas pranešimas, mygtukas neaktyvus; Account → Download History rodo užklausos rezultatą. Vien puslapio atnaujinimas / filtravimas likučio nekeičia.
4. Su Admin atidaryk Licenses, pasirink tą licenciją, įvesk Reason ir Reset counter. Grįžus klientu leidžiamas kitas perdavimas; auditas išsaugomas. Admin Releases puslapyje palik vieną Draft – jis neatsiranda kliento versijose, kol sąmoningai nepaspaudžiama Publish release.
5. Patikrink antrą kliento paskyrą, suspended / expired licenciją, mobilų meniu ir Tab → Enter veiksmą. Jūsų vietinės paskyros automatikoje nenaudotos; tai rekomenduojama asmeninė patikra.

DB schema, migracijos, esami įkelti failai ir saugomas turinys šiuo pavedimu nekeisti. Seni lietuviški produktų / planų pavadinimai ar istorinės audito reikšmės gali likti – tai duomenys, o ne naujos UI žymos. Skaitiklis tebėra perdavimo pradžių; nutrūkęs perdavimas automatiškai negrąžina kvotos. Commit / push / merge neatlikti. Toliau pateikiama ankstesnio A bloko istorinė ataskaita.

Atnaujinta 2026-12-07 (Europe/Vilnius). **BLOKAS A (seno plano promptai 2–7) įgyvendintas ir patikrintas.** Promptas 1 išsaugotas su pirkimo, savininko, CSRF, pay/pay ir pay/cancel regresijomis. Krepšelis, kuponai, pagalbos modulis ir kiti vėlesni blokai nepradėti. Išsamus tęstinumo įrašas: [AUTONOMOUS_PROGRESS](AUTONOMOUS_PROGRESS.md); istorinė pradžia: [BASELINE](BASELINE.md).

## Kas veikia

| Etapas | Įgyvendintas rezultatas | Pagrindiniai failai |
|---|---|---|
| 2: CreatorVault UI | Grafito / violetinis Bootstrap ir Razor UI, bendras ir atskiras Admin layout, vieša / kliento / Admin navigacija, fokusas ir skip-link, mobilus meniu, būsenos, tuščios būsenos, pavojingų veiksmų patvirtinimai. Pagrindiniai Login / Register / Logout puslapiai lietuviški su tikra Identity | Views/Shared, wwwroot/css/site.css, Areas/Identity/Pages/Account |
| 3: auditas | Autorius iš serverio arba aiški System:AdminSetup kilmė, UTC, veiksmas, objektas, priežastis, prieš / po ir koreliacija. Produktų, kategorijų, versijų, planų, licencijų bei CLI Admin suteikimo auditas toje pačioje DB transakcijoje. Filtruojamas ir puslapiuojamas Admin sąrašas, be keitimo / trynimo veiksmų | Core/AuditEntry.cs; Services/AuditService.cs, AuditReader.cs; Data/AdminSetup.cs; Areas/Admin/Controllers/AuditController.cs |
| 4: katalogas | Aprašymas, kategorija, tipai / žymos, AE suderinamumas, papildiniai, saugūs vietiniai SVG viršeliai, paieška, filtrai, leidžiamas rikiavimas ir ribotas puslapiavimas. Admin create/edit/archive/restore; kategorijų create/rename/archive; esami pirkiniai neištrinami | Core/Product.cs, Category.cs; Services/CatalogService.cs, ProductAdminService.cs, CategoryService.cs; Products ir Categories valdikliai / Views |
| 5: privatūs ZIP | Srautinė dydžio / ZIP signatūros / SHA-256 patikra; serverio saugyklos vardas, laikinas failas ir pervadinimas, kompensacinis valymas po DB klaidos. ProductRelease juodraštis, metaduomenų redagavimas, failo vientisumo patikra prieš publish, archive ir vieša istorija be saugyklos kelių. Paskelbtas ZIP nekeičiamas | Core/ProductRelease.cs; Services/LocalFileStorage.cs, ReleaseService.cs; Releases valdikliai / Views |
| 6: licencijų valdymas | Planas su limitu ir neprivalomu galiojimu; išduodama taisyklių kopija. TimeProvider galiojimo patikra. Admin suspend/activate/reset/limit/expiry/bulk (1–100 skirtingų ID) ir grant su priežastimi bei auditu. Grant sukuria 0 EUR Paid AdminGrant užsakymą ir OrderItem. Reset išsaugo raktą, aktyvumą ir istoriją; mažesnis limitas nesuklastoja skaitiklio | Core/License.cs, LicensePlan.cs, Order.cs; Services/LicensePlanService.cs, LicenseAdminService.cs; Admin LicensePlans ir Licenses |
| 7: atsisiuntimas | 32 atsitiktinių baitų savininko bilietas, 60 s galiojimas, DB laikomas tik SHA-256 hash. Išdavimas kvotos nenaudoja. GET iš naujo tikrina teises / būseną / galiojimą / kvotą / paskelbtą versiją; atidaro failą prieš nurašymą. Sąlyginiai SQL atnaujinimai sunaudoja bilietą ir vieną kvotą kartu su istorija vienoje transakcijoje. Srautinis ZIP, no-store, be range, HEAD atmetamas. Kliento ir Admin istorijos su filtrais | Core/DownloadTicket.cs, DownloadAttempt.cs; Services/DownloadService.cs; Downloads valdikliai ir Views; Licenses/Details |

Visos naujos funkcijos pasiekiamos per veikiančius UI veiksmus. Senas /Products/Create pašalintas, produkto forma perkelta į /admin/products/create. Išlaikyti ankstesni Orders ir Licenses adresai. Viešai archyvuotas produktas, kategorija ar numatytasis planas nebesiūlomi naujam pirkimui. Jau išduota licencija lieka susieta su istoriniu užsakymu ir gali naudoti paskelbtas nearchyvuotas versijas, jei jos pačios teisės leidžia.

## Realios patikros

| Patikra | Atliktas rezultatas |
|---|---|
| Web build | `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj`: sėkmingas; 0 klaidų / įspėjimų. Po mobiliojo audito CSS pataisos build vėl sėkmingas |
| Visas testų rinkinys | `dotnet test .\Tests\LicenseManager.Tests.csproj`: **81 praėjo, 0 nepraėjo, 0 praleista** (57 ankstesni ir 24 nauji A bloko atvejai) |
| DB / teisės / regresijos | Tikra laikina SQLite su migracijomis; pirkimo pakartojimai ir pay/cancel, savininkai, CSRF, tikri Identity prisijungimas / atsijungimas / registracija, Admin rolės, audito rollback, archyvavimas, ZIP hash / dydis / signatūra / trūkstamas failas / dubliavimas, plano kopija, expiry ir Admin veiksmai |
| Kvota ir bilietai | Dviem nepriklausomais DbContext vienalaikiai skirtingi bilietai paskutinei kvotai ir tas pats bilietas: vienas leidimas. Replay, zero limit, svetima licencija / versija, expiry / suspend / archive / missing file kvotos nenaudoja. Istorijos INSERT klaida atšaukia ir bilietą, ir kvotą |
| HTTP ZIP scenarijus | Pirkimas → apmokėjimas → bilietas → realūs ZIP baitai; SHA-256 / turinys, HEAD 405, Range siunčia visą failą ir vieną kvotą, no-store / be ETag, replay 404, limitas, audituotas Admin reset ir antras perdavimas |
| Grafinė naršyklė | Headless Edge per laikiną Playwright-core ir Kestrel su laikina DB / saugykla / paskyromis. Admin upload/publish, plano limitas, pirkimas, ZIP SHA-256, limito istorija, Admin reset / auditas ir antras ZIP, svetimo savininko 404. Darbalaukis 1440x1000 ir mobilus 390x844, mobilus meniu, klaviatūros skip-link / matomas fokusas. Po pataisos Products / Audit / Plans / Licenses / Downloads Admin puslapių scrollWidth=390 esant width=390. Puslapio JS klaidų nenustatyta |
| Įprasta programa su vietine DB | Kestrel Development, tik GET: /Products, CSS, Bootstrap, JS, SVG, Login ir Register 200; anoniminiai /admin/products, /Licenses, /downloads/history 302 į prisijungimą. Procesas sustabdytas |
| Migracijos / vientisumas | Visos penkios A migracijos pritaikytos. `dotnet ef migrations has-pending-model-changes --no-build`: skirtumų nėra. Ankstesnės programos lentelės pagal senus stulpelius / įrašus identiškos kopijai; integrity_check ir foreign_key_check sėkmingi |
| Endpointai | [actual-endpoints.csv](actual-endpoints.csv): **52 savo MVC metodo / kelio įrašai**, eksportuoti iš runtime action metadata; tikrinama visų Admin rolė ir visų keičiančių MVC veiksmų antiforgery. Tai nėra visų endpointų individualios HTTP patikros teiginys |

Naršyklės nuotraukos ir laikini testų failai palikti `%TEMP%\CreatorVault-browser-e30cd8272c2f41a08839d87314f24ff3`: admin-desktop.png, audit-desktop.png, license-limit-desktop.png, catalog-mobile.png, license-mobile.png, admin-mobile.png. Juose tik netikri duomenys; į Git nekeliami. Visi šio darbo testiniai serveriai sustabdyti. Papildomų gamybinio projekto paketų neprireikė; playwright-core įdiegtas tik laikiname kataloge.

## Schema ir esami duomenys

Prieš taikymą naudota SQLite backup API, patikrintas kopijos vientisumas ir ryšiai. Kopija: `%TEMP%\LicenseManager.Practice-backups\before-block-a-20261207T195357Z.db`. Pritaikytos:

1. 20261207191514_AddAudit.
2. 20261207192117_ExpandCatalog.
3. 20261207192647_AddProductReleases.
4. 20261207193420_AddLicenseManagement.
5. 20261207194111_AddControlledDownloads.

Seni produktai gauna kategoriją #1, saugų viršelį ir numatytą planą #1. Seni licencijų raktai, aktyvumas, limitai ir skaitikliai nepakeisti; expiry=null. Senų migracijų neperrašyta, DB netrinta, tikri demo pirkimai ar paskyros vietinėje DB nekurtos.

Pirmą migravimo bandymą smėliadėžėje nutraukė Windows EventLog prieigos klaida (po AddAudit, prieš ExpandCatalog vykdymą). Oficialiu leidimo mechanizmu tas pats update įprasto naudotojo teisėmis užbaigtas sėkmingai. EF perspėjo apie SQLite lentelių perstatymo PRAGMA operacijas už transakcijos ribų; įspėjimai neišjungti, backup ir galutinis senų duomenų palyginimas atlikti. HTTP profilis perspėjo apie nenustatytą HTTPS peradresavimo portą; įprastai naudoti https profilį.

## Saugyklos nustatymai ir ribos

- Numatyta privati vieta: `%LOCALAPPDATA%\CreatorVault\PrivateStorage`, už Web / wwwroot ribų. Serverio nustatymai `FileStorage:RootPath` ir `FileStorage:MaxUploadBytes` per User Secrets / aplinką (`FileStorage__RootPath`, `FileStorage__MaxUploadBytes`). Dydis konfigūruojamas iki 100 MB serverio ribos; numatyta 100 MB. Kestrel / multipart riba leidžia papildomą 1 MB formos apvalkalui; pats failas visada tikrinamas srautu.
- Tikrų ZIP vietinei DB nepridėta: prieš pirmą rankinį atsisiuntimą Admin turi įkelti ir paskelbti bandomą produkto ZIP. Galima naudoti mažą savą ZIP arba laikino naršyklės testo demo.zip.
- Signatūros patikra nėra antivirusinis skenavimas. ZIP neišpakuojamas / nevykdomas. DB ir diskas neturi bendros ACID transakcijos; po proceso nutrūkimo tarp failo pervadinimo ir DB commit gali likti failas be DB įrašo. Įprastos DB klaidos kompensuojamos.
- Limituojamos **perdavimo pradžios**, ne pilnai gauti failai. Nutraukus pradėtą perdavimą kvota automatiškai negrąžinama; Admin gali audituotai atstatyti. Struktūrizuotas savitarnos pagalbos / reset prašymas yra vėlesnio prompto 11 dalis.
- SQLite užrakto laukimas 5 s; atsisiuntimo operacijai iki 3 bandymų, po jų Busy. Jei DB ilgai nepasiekiama, net Busy istorijos gali nepavykti išsaugoti; tada rašomas saugus įspėjimas be bilieto / rakto. Kitos verslo atmetimo istorijos išsaugomos DB. Automatinių ticket / istorijos valymo ir ZIP antiviruso darbų nepridėta.
- Pilni bilietai verslo loguose nefiksuojami, DB saugo hash; EF sensitive logging neįjungtas, ASP.NET request info pagal esamą konfigūraciją nerodomas. Išorinio proxy / prieigos logavimo atveju /downloads/{ticket} turi būti redaguojamas / nefiksuojamas. Referrer-Policy=no-referrer ir privatūs atsakymai no-store.
- Pagrindiniai Identity UI puslapiai lokalizuoti; papildomi bibliotekos Identity puslapiai ir realus el. laiškų tiekėjas šiame bloke neperkurti. Tikri mokėjimai, krepšelis, kuponai ir likę moduliai lieka vėlesniems blokams.

## Trumpa naudotojo naršyklės patikra

Tai rekomenduojami veiksmai su jūsų vietinėmis bandomomis paskyromis. Aukščiau nurodyta automatinė grafinė patikra juos atliko su atskirais netikrais duomenimis.

1. Paleisk `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --launch-profile https`. Pagal dabartinį profilį atidaryk `https://localhost:7001/Products`; tikrink terminalo adresą.
2. Prisijunk esamu Admin. „Administravimas“ → „Produktai“: sukurk / redaguok produktą, parink kategoriją ir planą. Prireikus planą sukurk per „Licencijų planai“. Bandomam scenarijui nustatyk limitą 1 ir priskirk šį planą produktui.
3. Produkto eilutėje „ZIP versijos“ → „Įkelti ZIP“ → „Paskelbti“. Patikrink versijos SHA-256 ir viešą produkto versijų istoriją. Įkelto ZIP negalima gauti tiesioginiu viešu failo keliu.
4. Atskiroje naršyklės sesijoje prisijunk klientu, pasirink „Pirkti“, sukurk užsakymą ir imituok apmokėjimą. UI turi aiškiai rodyti „Mokėjimo imitacija – tikri pinigai nenuskaitomi“.
5. „Mano biblioteka“ → „Peržiūrėti licenciją“ → „Atsisiųsti ZIP“. Gavęs failą, dar kartą bandyk iš seno puslapio arba atnaujink jį: matomas pasiektas limitas, „Perdavimų istorijoje“ yra atmetimas. Pakartotas jau panaudotas bilieto URL nesuteikia antro failo.
6. Admin → „Licencijų valdymas“ → pasirink licenciją → įrašyk priežastį → „Atstatyti skaitiklį“. „Veiksmų audite“ patikrink License.Reset; klientas vėl gali pradėti vieną perdavimą. Taip pat patikrink suspend / activate, limitą 0 ir galiojimą praeityje.
7. Antru klientu atidaryk pirmojo licencijos / užsakymo adresą: 404. Patikrink filtrus, mobilų meniu ir klaviatūros Tab. Tik po savo peržiūros atlik commit.

## C# matavimas ir Git

Roslyn sintaksiniu analizatoriumi už repo ribų pašalinti komentarai ir tuščios eilutės; bin/obj, tools, generated failai, Razor/HTML/CSS/JS neįtraukti. Core: 423 fizinės / 348 kodo; Web be migracijų: 2064 / 1789. Bendrai **2487 fizinės / 2137 kodo eilutės**, arba **1624**, atmetus vien skliaustus / kabliataškius turinčias eilutes. Web suma apima šio darbo ranka rašytus naudojamus pagrindinių Identity puslapių handlerius, ne sugeneruotą blanket scaffolding.

Atskirai: Tests 1409 fizinės / 1232 kodo; migracijos ir snapshot 6450 / 4982; konsolinis prototipas 128 / 109. Tai nėra įrodymas, kad kiekvienas senas Core metodas kviečiamas per UI, ir **5000+ tikslas dar nepasiektas**. Visi nauji A paslaugų / modelių rinkiniai sujungti su veikiančiais UI, HTTP arba esamu CLI.

Pradžioje buvo tik naudotojo neįtrauktas docs/CODEX_3_UZDUOTYS.md, jis nepakeistas. AGENTS papildytas tik A bloko vidinių etapų taisykle. Commit, push, merge ir publikavimas neatlikti.

## Paprastas paaiškinimas

Klientas gali nusipirkti produktą ir iš savo bibliotekos gauti tikrą privatų ZIP. Serveris tikrina savininką, licencijos galiojimą ir likusį limitą; vienas bilietas panaudojamas tik vieną kartą. Administratorius valdo produktus, versijas, planus ir licencijas, o jo pakeitimai lieka audito istorijoje. Skaitiklis reiškia pradėtus perdavimus, todėl nutrūkęs siuntimas nelaikomas automatiškai atšauktu. Pirkimas tebėra akademinė imitacija, o esami duomenys išsaugoti.
