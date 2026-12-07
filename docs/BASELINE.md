# Pradinė vietinio projekto būklė

Patikrinta 2026-12-07 (Europe/Vilnius), šaka `feature/creatorvault-expansion`, HEAD `e6f8f65`. Tai vietinių failų matavimas ir kodo peržiūra, o ne nukopijuoti seno plano skaičiai. Promptas 0 nekeičia programos kodo.

## Git, aplinka ir patikrų rezultatai

Pradinis `git status --porcelain=v1 --untracked-files=all`:

```text
?? docs/CODEX_PLANAS.md
?? docs/planned-endpoints.csv
```

Tai naudotojo jau turėti failai; šiame etape jų turinys nekeistas. Pradinio sekamų failų diff nebuvo. Ankstesnių `AGENTS.md` repo medyje (įskaitant paslėptus aplankus) ir tėviniuose aplankuose nuo disko šaknies iki repo nerasta.

| Patikra | Faktinis rezultatas |
|---|---|
| `dotnet --info` | SDK 10.0.401, MSBuild 18.9.11; Windows x64; .NET ir ASP.NET Core runtime 10.0.12 |
| Projektai | Core, Web, Tests ir šakninis konsolinis projektas; visi `net10.0`; solution ir global.json nėra |
| `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj` | Exit 0; 0 klaidų, 0 įspėjimų; Core ir Web sukompiliuoti |
| `dotnet test .\Tests\LicenseManager.Tests.csproj` | Exit 0; iš viso 41 testavimo atvejis, 41 praėjo, 0 nepraėjo, 0 praleista |
| `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --no-build --launch-profile http` | Procesas pradėjo klausyti localhost:5232; DPAPI iššifravimo ir Windows EventLog prieigos klaidos; pirmas GET `/` nutrūko be HTTP atsakymo |
| Naršyklė, prisijungimas ir Admin forma | Nepatikrinta; rankiniai žingsniai pateikti STATUS |
| DB migracijų taikymas | Nevykdytas; esamos DB istorija ir indeksai tik nuskaityti |
| Konsolinio prototipo build / vykdymas | Nevykdyta; jis nepriklauso Web apimties tikslui |

Esami testai referencuoja tik Core. Jie tikrina Product konstruktoriaus validaciją ir License konstruktorių, raktą, aktyvumą, limitą bei skaitiklį. Jie netikrina EF/SQLite, Order, pirkimo paslaugos, HTTP, CSRF, savininko kontrolės ar lygiagretumo. 41 yra vykdytojo parodytas atvejų skaičius, įskaitant `[Theory]` duomenų eilutes, ne 41 skirtingas metodo aprašas.

## Funkcijų inventorius

| Sritis | Kas realiai yra kode | Ribos / patikros lygis |
|---|---|---|
| Produktai | Viešas sąrašas iš SQLite, rikiuojamas pagal Id; Admin Create GET/POST, DataAnnotations, ModelState, CSRF, decimal kaina | Yra valdikliai ir Razor; HTTP šiame etape nepatvirtinta; nėra paieškos, filtrų, puslapiavimo, detalaus puslapio, redagavimo ar archyvavimo |
| Identity | AddDefaultIdentity, unikalus el. paštas, bent 8 simbolių slaptažodis, nereikalaujamas paskyros patvirtinimas, rolės ir Razor Pages; prisijungimo / registracijos nuorodos ir POST logout | Naudojama bibliotekos UI, lokalaus Identity scaffolding nėra; sesijos ir paskyrų kūrimas šiame etape netikrinti |
| Admin teisės | Products.Create serverio Admin autorizacija; `--assign-admin` tik Development, suteikia rolę esamai paskyrai per UserManager / RoleManager | CLI nėra HTTP endpointas; jis nepaleistas, rolių duomenys nekeisti |
| Product | Teigiamas rankinis Id, netuščias pavadinimas, neneigiama decimal kaina; konstruktorius EF ir konstruktorius be Id | Core testai praėjo; dabartinės public savybės pačios nekartotinai nevaliduoja pakeitimų |
| License | Raktas, aktyvumas, limitas, skaitiklis, CanDownload / TryUseDownload, suspend / activate / reset / change limit; OrderItem ryšys | Core testai praėjo; nėra realaus ZIP, galiojimo datos ar saugios kvotos konkurencijos DB lygiu |
| Order / OrderItem | Pending / Paid / Cancelled perėjimai, tik Pending leidžiami pakeitimai, netuščio užsakymo apmokėjimas, UTC sukūrimas, decimal kainos kopija | Modeliai ir EF ryšiai yra; jų scenarijų testų nėra; to paties OrderItem objekto dubliavimas draudžiamas, tai nėra produkto unikalumo taisyklė |
| PurchaseService | Checkout projekcija; užsakymo kūrimas iš DB kainos; savininko filtrai order / licencijų užklausose; mokėjimo imitacija su 3 atsisiuntimų licencija kiekvienai eilutei, atšaukimas, pakartojimo rezultatai ir konfliktų catch | **Neprijungta:** nėra DI registracijos, kviečiančių valdiklių ar puslapių; esama logika nėra naršyklėje veikiantis pirkimas |
| EF ir demonstraciniai produktai | AppDbContext paveldi IdentityDbContext; Products, Orders, OrderItems, Licenses; Restrict ryšiai, unikalūs indeksai, 3 produktai HasData | Trys migracijos jau pritaikytos vietinėje DB; tai ne visas demonstracinių paskyrų ir pirkimų rinkinys |
| UI | Bootstrap, standartinis Home / Privacy / Error, produktų lentelė, kūrimo forma ir Identity navigacija | Bendrame Layout dar nėra produktų / užsakymų / licencijų navigacijos; CreatorVault dizainas neįgyvendintas |
| Likusi platforma | Nėra įgyvendintų modulių | Krepšelis, kuponai, privatūs ZIP, versijos, tikri atsisiuntimai, planai, pagalba, pranešimai, atsiliepimai, klientų valdymas, auditas, ataskaitos ir API dar planuojami |

`PurchaseService.cs` fiziškai yra `LicenseManager.Web/ViewModels`, tačiau namespace yra `LicenseManager.Web.Services`. Tai netrukdo dabartiniam build, bet failas turi būti perkeltas prompto 1 metu be kopijavimo. `Program.cs` nėra nei Services using, nei `AddScoped<IPurchaseService, PurchaseService>()`. Užsakymo / licencijų ViewModel failai naudojami tik šioje neprijungtoje paslaugoje, ne veikiančiuose Razor puslapiuose.

## DB būklė ir svarbi nebaigta taisyklė

Vietinis `LicenseManager.Web/licenseManager.db` egzistuoja (147456 baitai), Git jo neseka; `.gitignore` atmeta SQLite DB ir jų pagalbinius failus. Python standartine sqlite3 biblioteka atidaryta URI `mode=ro`, įjungtas `PRAGMA query_only=ON`; skaityti tik schemos indeksai ir migracijų pavadinimai. Paskyrų, el. paštų, slaptažodžių hash ir licencijų raktų reikšmės neskaitytos / nepublikuotos.

Pritaikytos migracijos:

1. `20261107174236_InitialProducts`
2. `20261107234331_AddIdentity`
3. `20261108232112_AddOrdersAndLicenses`

Unikalūs `IX_Licenses_OrderItemId` ir `IX_Licenses_LicenseKey` jau yra migracijoje, snapshot ir tikroje vietinėje DB. `Order.PaymentStatus` dabartiniame EF modelyje nėra concurrency token. Vien `DbUpdateConcurrencyException` gaudymas neapsaugo mokėjimo nuo lygiagretaus atšaukimo; vienas unikalus indeksas neišsprendžia visų būsenų konfliktų. `PayAsync` vienu SaveChanges išsaugo būseną ir naujas licencijas, bet pay/pay, pay/cancel, pakartojimus ir savininko kontrolę dar reikia patvirtinti SQLite integraciniais testais. Schema šiame etape nekeista, atsarginė kopija nekurta.

## C# apimtis ir matavimo metodas

Matuoti tik repo `.cs` failai, neįtraukiant bin/obj, tools ir .git. Pagrindinė grupė yra tik Core ir Web be Migrations; testai, konsolė ir visos migracijų rūšys pateikiami atskirai. Razor, HTML, CSS, JS, bibliotekų šaltiniai ir generuotas obj kodas neįtraukti. Šie skaičiai **tikslūs pagal toliau nurodytą sintaksinį metodą**, bet jie nėra visų eilučių naudojimo vykdymo metu įrodymas ar dėstytojo patvirtinta metodika.

Naudota laikina .NET 10 konsolinė matavimo priemonė už repo ribų. Ji referencuoja SDK `Roslyn/bincore/Microsoft.CodeAnalysis.dll` ir `Microsoft.CodeAnalysis.CSharp.dll`, be NuGet paketo ar programos projekto pakeitimo. Kiekvienam failui:

1. Fizinių eilučių skaičius atitinka `ReadAllLines`: vien galutinio newline sukurta tuščia paskutinė eilutė papildomai neskaičiuojama.
2. Netuščia eilutė turi bent vieną ne tarpo simbolį originaliame tekste, todėl dar apima komentarus ir direktyvas.
3. Kodo eilutė turi bent vieną ne tarpo simbolį Roslyn `CSharpSyntaxTree.ParseText(source).GetRoot().DescendantTokens()` tokeno `Span` ribose. Komentarų trivia ir preprocesoriaus direktyvos neįskaičiuojamos; `//` string viduje lieka kodu. Toje pačioje eilutėje likęs kodas skaičiuojamas vieną kartą. Įskaičiuojami using, namespace, deklaracijos, savybės ir skliaustai.

Algoritmo esmė, kad vėliau būtų galima atkartoti matavimą:

```csharp
var source = SourceText.From(File.ReadAllText(file));
var tree = CSharpSyntaxTree.ParseText(source);
var codeLines = new HashSet<int>();
foreach (var token in tree.GetRoot().DescendantTokens())
    for (int p = token.Span.Start; p < token.Span.End; p++)
        if (!char.IsWhiteSpace(source[p]))
            codeLines.Add(source.Lines.GetLineFromPosition(p).LineNumber);
var physical = source.Lines.Count(line => line.Start < source.Length);
var nonblank = source.Lines.Count(line => !string.IsNullOrWhiteSpace(line.ToString()));
var code = codeLines.Count;
```

Tai eilučių, ne instrukcijų ar sudėtingumo matas. Migracijų kodo suma skiriasi nuo seno plano 1301: dabartinis tokenų metodas neskaičiuoja direktyvų. Galutinis naudojamo kodo auditas ir repo išsaugota matavimo priemonė lieka promptui 17.

| Grupė | Failai | Fizinės | Netuščios su komentarais | Kodo eilutės |
|---|---:|---:|---:|---:|
| Core | 5 | 302 | 246 | 233 |
| Web be Migrations | 13 | 673 | 541 | 507 |
| **Core + Web šaltinis** | **18** | **975** | **787** | **740** |
| Tests (atskirai) | 2 | 406 | 329 | 296 |
| Migracijų Up / Down failai (atskirai) | 3 | 407 | 367 | 354 |
| Migracijų Designer failai (sugeneruoti, atskirai) | 3 | 814 | 626 | 611 |
| ModelSnapshot (sugeneruotas, atskirai) | 1 | 441 | 333 | 329 |
| **Visos Migrations, įskaitant snapshot (neįtraukiama)** | **7** | **1662** | **1326** | **1294** |
| Šakninis konsolinis Program.cs (neįtraukiama) | 1 | 128 | 111 | 109 |

Pagrindinių failų detalizacija (keliai nuo repo šaknies):

| Failas | Fizinės | Netuščios | Kodo |
|---|---:|---:|---:|
| LicenseManager.Core/License.cs | 120 | 96 | 90 |
| LicenseManager.Core/Order.cs | 83 | 67 | 64 |
| LicenseManager.Core/OrderItem.cs | 42 | 35 | 31 |
| LicenseManager.Core/OrderPaymentStatus.cs | 6 | 6 | 6 |
| LicenseManager.Core/Product.cs | 51 | 42 | 42 |
| LicenseManager.Web/Controllers/HomeController.cs | 24 | 20 | 20 |
| LicenseManager.Web/Controllers/ProductsController.cs | 56 | 47 | 41 |
| LicenseManager.Web/Data/AdminSetup.cs | 53 | 41 | 39 |
| LicenseManager.Web/Data/AppDbContext.cs | 79 | 65 | 54 |
| LicenseManager.Web/Models/ErrorViewModel.cs | 8 | 6 | 6 |
| LicenseManager.Web/Program.cs | 85 | 62 | 55 |
| LicenseManager.Web/Services/IPurchaseService.cs | 18 | 12 | 11 |
| LicenseManager.Web/Services/PurchaseOutcome.cs | 12 | 11 | 11 |
| LicenseManager.Web/ViewModels/CheckoutViewModel.cs | 8 | 8 | 7 |
| LicenseManager.Web/ViewModels/CreateProductViewModel.cs | 15 | 13 | 13 |
| LicenseManager.Web/ViewModels/MyLicenseViewModel.cs | 18 | 12 | 11 |
| LicenseManager.Web/ViewModels/OrderDetailsViewModel.cs | 25 | 17 | 15 |
| LicenseManager.Web/ViewModels/PurchaseService.cs | 272 | 227 | 224 |

**740 negalima vadinti 740 jau naudojamų platformos eilučių.** Neprijungtas pirkimo rinkinys (PurchaseService, IPurchaseService, PurchaseOutcome ir Checkout / OrderDetails / MyLicense modeliai) sudaro 353 fizines, 287 netuščias ir **279 kodo eilutes**. Likę failai sudaro 622 fizines, 500 netuščias ir **461 kodo eilutę**; tai failų, susietų su Web / EF / Admin CLI, apimtis, ne patvirtinimas, kad kiekvienas Core metodas dabar naudojamas per UI. HomeController ir ErrorViewModel dar sudaro 26 šabloninio kodo eilutes; visą pagrindinį šaltinį atmetus šiuos du failus lieka 714, o kartu atmetus ir neprijungtą rinkinį – 435. Nė vienas šių skaičių neįrodo pasiekto daugiau nei 5000 naudojamų C# eilučių tikslo.

## MVC action ir endpointų būklė

Peržiūrėti visi du esami valdikliai: **6 vieši savo MVC action metodai**, iš jų 3 Products ir 3 Home. Konstruktoriai, Core / paslaugų metodai ir AdminSetup CLI neįskaičiuoti. [actual-endpoints.csv](actual-endpoints.csv) yra rankinis šaltinio kodo inventorius, ne runtime action descriptor / endpoint metadata eksportas. Paleistos programos maršrutų veikimas šiame etape nepatvirtintas.

Maršrutas Program.cs yra `{controller=Home}/{action=Index}/{id?}`. Lentelėje pateikti įprasti konkretūs adresai; pasirenkamas id ir alias nesukuria naujos verslo funkcijos.

| Valdiklis / action | HTTP apribojimas kode | Įprastas adresas | Prieiga |
|---|---|---|---|
| Products.Index | Nėra (`ANY`) | /Products, alias /Products/Index | Vieša |
| Products.Create be modelio | GET | /Products/Create | Admin |
| Products.Create su modeliu | POST + ValidateAntiForgeryToken | /Products/Create | Admin |
| Home.Index | Nėra (`ANY`) | /, alias /Home ir /Home/Index | Vieša |
| Home.Privacy | Nėra (`ANY`) | /Home/Privacy | Vieša |
| Home.Error | Nėra (`ANY`) | /Home/Error | Vieša |

`ANY` reiškia, kad action neturi HTTP metodo apribojimo; tai nėra daugybė suskaičiuotų HTTP endpointų. Identity puslapius suteikia išorinė biblioteka per `MapRazorPages`; standartinės registracijos, prisijungimo ir atsijungimo nuorodos yra kode, bet pilnas bibliotekos maršrutų rinkinys dabar neinventorizuotas. Statiniai `MapStaticAssets` failai taip pat atskiriami nuo verslo action skaičiaus.

`planned-endpoints.csv` patikrinta **92 eilutės**, pasikartojančių method/path porų nėra. Esamas /Products sąrašas atitinka tik dalį planuojamo GET /products reikalavimų: filtrų, paieškos, rikiavimo pasirinkimo ir puslapiavimo nėra. Esami /Products/Create GET/POST dar nėra planuojami /admin/products/create maršrutai. Taigi yra 3 produktų action metodai ir dalinis katalogo scenarijus, tačiau nė vieno planuojamo CSV įrašo ši patikra nežymi visiškai užbaigtu pagal jo reikalavimus. Užsakymų ir licencijų action metodų šiuo metu yra 0. Galutinis runtime eksportas bei išsamus palyginimas priklauso promptui 17.
