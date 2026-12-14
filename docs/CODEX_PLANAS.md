# Skaitmeninių produktų platforma: įgyvendinimo planas ir Codex promptai

**2026-12-14 papildymas:** stale moderation / licencijų renewals / CSV grants / lifecycle reminders ir sąlyginė API key rotation įgyvendinti pagal atskirą naudotojo pavedimą. Dabartiniai skaičiai5004 kvalifikuojamos eilutės/3934 be brace-only,154/154, 141 runtime; senesni 4053 / 118 yra istorija. English UI ir currency / ownership / atomic taisyklės išlieka. Aktualu STATUS / FINAL_REPORT.

**Naujausias 2026-12-08 pavedimas:** autorizuotas visas C blokas po currency UI pataisos. Visa svetainė tebėra English (en-GB / UTC); senesni kalbos / „C nepradėti“ nurodymai šiam pavedimui nebetaikomi. API, Reports, Development demo ir sąlyginiai bundles įgyvendinti; faktinės patikros / LOC tikslo trūkumas ir migravimo procedūros ribotumas — STATUS / FINAL_REPORT, o ne senų promptų planiniai skaičiai.

**2026-12-08 valiutų ir UX taisyklė prieš C:** palaikomos EUR / USD / GBP yra atskiros administratoriaus kainos, ne EUR pervadinimas ar FX. Currencies:Supported konfigūracija ir CurrencyCatalog / PricingService yra autoritetingi; dabartinė precision=2. Product.Price yra tik istorinis / suderinamumo EUR laukas; kitoms valiutoms naudoti ProductPrice ir bendrą servisą. Order.Currency ir pinigų / plano kopijos yra istorinės. Būsimi API turi grąžinti ISO valiutą ir aiškius minor units / precision, o trūkstamą kainą skirti nuo 0. Reports / dashboard / CSV privalo grupuoti pagal užsakymo valiutą (įskaitant istorines); skirtingų valiutų nesumuoti ir nekonvertuoti automatiškai. API kūrimas / ataskaitos tebėra C apimtis, ši užduotis jų nepradeda. Admin unread per administrator, checkout review ir reset vidinių / kliento žinučių taisyklės D022–D024 privalomos vėlesniems pakeitimams.

**Naujausia UI taisyklė (naudotojo pavedimas prieš B bloką):** visa klientų, Admin ir Identity UI anglų kalba, įskaitant validaciją ir paslaugų pranešimus; en-GB formatas ir UTC žymos. Ši taisyklė pakeičia žemiau esančius istorinius lietuviško UI reikalavimus. Dokumentacija / galutinės ataskaitos lieka lietuviškos, saugomas naudotojų turinys neverčiamas. My Library turi tiesioginį apsaugotą Download ZIP, o upload → draft → publish lieka atskiri veiksmai. B blokas (8–13) įgyvendintas pagal 2026-12-08 pavedimą; C nepradėti be atskiros užduoties.

**Failų pavadinimai ir vieta projekte:**

- Šis planas: `docs/CODEX_PLANAS.md`.
- Endpointų sąrašas: `docs/planned-endpoints.csv`.

## 1. Ką iš tikrųjų turime dabar

| Grupė | Visos fizinės C# eilutės | C# eilutės be tuščių eilučių ir komentarų |
|---|---:|---:|
| LicenseManager.Core | 302 | 233 |
| LicenseManager.Web, be Migrations | 673 | 507 |
| Pagrindinės programos suma | **975** | **740** |
| Senas konsolinis Program.cs, atskirai | 128 | 109 |
| Tests, atskirai | 406 | 296 |
| Migrations ir ModelSnapshot, atskirai | 1662 | 1301 |

Skaičiavimas atliktas C# leksiniu analizatoriumi, pašalinant komentarų žetonus ir skaičiuojant likusias netuščias eilutes. Į 740 įeina ir esami standartiniai HomeController bei ErrorViewModel: juos atmetus lieka 714. Deklaracijos, naudojami ViewModels, sąsajos ir skliaustų eilutės įskaičiuotos. Tai nėra 740 sudėtingų algoritminių veiksmų. Dėstytojo skaičiavimo būdas gali skirtis.

Veikia / jau yra kode: produktų sąrašas ir pridėjimas, validacija, Identity registracija bei prisijungimas, Admin rolė, licencijos klasės taisyklės, užsakymo modelis ir ryšiai, produktų ir licencijų testai.

Naujausias commit jau turi IPurchaseService, PurchaseOutcome, pirkimo paslaugą ir keturis naujus ViewModel failus. Tačiau:

- `PurchaseService.cs` yra `LicenseManager.Web/ViewModels`, nors jo namespace ir paskirtis yra Services. Tai savaime nebūtinai kompiliavimo klaida, bet failą reikia perkelti.
- `LicenseManager.Web/Program.cs` nėra `AddScoped<IPurchaseService, PurchaseService>()`.
- Nėra OrdersController ir LicensesController bei jų Views; paslaugos metodai dar nėra naršyklėje pasiekiamos funkcijos.
- Pirkimo paslauga gaudo DbUpdateConcurrencyException, tačiau Order.PaymentStatus dabar nesukonfigūruota kaip concurrency token. Vien catch neįgyvendina tokios apsaugos.
- Valdikliuose yra 6 vieši MVC action metodai: 3 ProductsController ir 3 standartiniame HomeController. Tai nėra bendras visų ASP.NET maršrutų skaičius: Identity pateikia papildomus puslapius, o tradicinis MVC routing gali turėti alternatyvius URL.

Toliau nerašoma ant prielaidos, kad pirkimas jau veikia.

## 2. Galutinis produktas

Sukurti internetinę skaitmeninių produktų pardavimo ir prieigos platformą. Pavyzdiniai produktai – After Effects presetų, perėjimų, LUT ir overlay rinkiniai. Universitetinei versijai apmokėjimas imituojamas, be tikrų pinigų ir be Shopify ar mokėjimų tiekėjo integracijos.

Klientas naršo katalogą, deda produktus į krepšelį, taiko kuponą, imituoja apmokėjimą, gauna licencijas ir atsisiunčia jam priklausančias produktų versijas. Administratorius valdo katalogą, ZIP failus, licencijas, klientus, pagalbos užklausas ir ataskaitas. Licencijos raktas identifikuoja teisę sistemoje; jis pats savaime neužrakina jau atsisiųsto AE presetų failo.

### Funkcijos ir preliminari C# apimtis

Tai galutinės sistemos modulių apimties planavimo intervalai, įskaitant panaudotą dabartinį kodą. Tai nėra reikalavimas kiekvieną modulį ištempti iki intervalo. Neskaičiuojami testai, migracijos, sugeneruoti Identity puslapiai, konsolinis prototipas, matavimo įrankiai, Razor, HTML, CSS, JS, komentarai ir tuščios eilutės.

| Modulis | Vertė ir pagrindinės taisyklės | Orientacinės C# eilutės |
|---|---|---:|
| Katalogas ir produkto administravimas | Kategorijos, aprašymai, AE suderinamumas, pluginų reikalavimai, paieška, filtrai, archyvavimas | 500–700 |
| Krepšelis, kainodara, kuponai | Serverio kainos, procentinė / fiksuota nuolaida, galiojimas, panaudojimo ribos | 600–800 |
| Užsakymai ir mokėjimo imitacija | Kainų kopijos, būsenų perėjimai, vienkartinis licencijų išdavimas, istorija | 500–700 |
| Failai, versijos ir atsisiuntimai | Privati saugykla, SHA-256, paskelbimas, vienkartiniai bilietai, lygiagrečių užklausų kontrolė | 750–950 |
| Licencijos ir planai | Limitai, galiojimas, individualūs ir masiniai administratoriaus veiksmai, rankinis suteikimas | 550–750 |
| Pagalba ir atstatymo prašymai | Pokalbis, būsenos, susieta licencija, vienkartinis prašymo patvirtinimas | 450–600 |
| Pranešimai sistemoje | Pirkimo, atsakymo, versijos ir licencijos pokyčių pranešimai | 200–350 |
| Patvirtintų pirkėjų atsiliepimai | Pirkimo tikrinimas, vienas atsiliepimas produktui, moderavimas | 250–400 |
| Klientai ir teisės | Klientų paieška, blokavimas, saugus rolių keitimas | 300–450 |
| Auditas, dashboard ir ataskaitos | Tikri DB rodikliai, filtrai, CSV, administratoriaus veiksmų istorija | 550–750 |
| Integracijų API ir API raktai | Tik savininko duomenys, scopes, galiojimas, atšaukimas, paslapčių hash | 450–650 |
| Bendra infrastruktūra | EF konfigūracija, naudojami įvesties / išvesties modeliai, puslapiavimas, klaidų tvarkymas, demo duomenys | 300–450 |
| **Planavimo suma** | **Ne pažadas apie dar neparašytą kodą** | **5400–7550** |

Saugiau planuoti apie 6500 realiai naudojamų C# eilučių ir galutinai pamatuoti. Jeigu gerai įgyvendinta sistema išeina trumpesnė, pirmiausia tikrinamos praleistos funkcijos. Kodo kopijavimas, bereikalingos sąsajos ir dirbtinis skaidymas nenaudojami kiekiui didinti.

Testus paliekame dėl veikimo patikrinimo, tačiau į 5000 ribą neįtraukiame. Vien pasiektas eilučių skaičius neužtikrina pažymio.

### Endpointai

Pridėtame `planned-endpoints.csv` yra **92 planuojami verslo endpointai**. GET ir POST to paties URL yra du skirtingi endpointai. Į skaičių neįeina standartiniai Home / Error, statiniai failai, Identity puslapiai ir paslaugų metodai. Tai projektavimo sąrašas; galutinis faktinis sąrašas turi būti ištrauktas iš įgyvendintos programos. Jis gali pasikeisti dėl pagrįstų dizaino sprendimų.

## 3. Architektūra

Išlaikyti .NET 10, ASP.NET Core MVC, EF Core, SQLite ir Identity. Nekeisti projekto į React, mikroservisus ar kitą sistemą vien dėl apimties.

- `LicenseManager.Core`: naudojamos esybės, enum ir verslo taisyklės.
- `LicenseManager.Web/Services`: pirkimų, katalogo, failų, licencijų, pagalbos, ataskaitų ir kitų scenarijų paslaugos.
- `LicenseManager.Web/Controllers`: kliento ir vieši valdikliai.
- `LicenseManager.Web/Areas/Admin`: administratoriaus valdikliai ir puslapiai su Admin autorizacija.
- `LicenseManager.Web/Controllers/Api`: integracijų API.
- `LicenseManager.Web/ViewModels`: tik realiai naudojami formų ir puslapių modeliai.
- `LicenseManager.Web/Data`: AppDbContext, pritaikytos EF konfigūracijos, demonstraciniai duomenys.
- `Tests`: esami ir nauji scenarijų testai.
- `docs`: reikalavimai, planas, būsenos, endpointų inventorius, demonstravimo instrukcija.
- `tools`: kodo ir endpointų matavimo priemonės, neįskaičiuojamos į programos kvotą.

Paslaugos atlieka taisykles ir operacijas; MVC ir API naudoja tas pačias taisykles. Nekurti antro lygiagretaus verslo logikos varianto API. Nereikia generic repository sluoksnio virš kiekvieno DbSet.

## 4. UI kryptis

Darbinis vardas UI – **CreatorVault**. Projekto akademinį pavadinimą palikti README ir pristatyme.

- Tamsus grafito fonas #0B0F14, pakeltas paviršius #141B24, violetinis akcentas #8B5CF6, šviesus tekstas #E8EDF4. Spalvas tikrinti dėl kontrasto, ypač mygtukų ir mažo teksto.
- Produktų katalogas kaip kūrybinių resursų biblioteka: viršeliai, kaina, kategorija, AE versijos ir reikalingų pluginų žymos.
- Produkto puslapis: viršelis, suderinamumas, failų / versijų istorija, aiškus pirkimo veiksmas, atsiliepimai.
- Kliento biblioteka: paieška, produktų viršeliai, licencijos būsena, likę atsisiuntimai, atsisiuntimo ir pagalbos veiksmai.
- Administratoriaus panelė: šoninė navigacija, rodikliai iš DB, filtrai, būsenų žymos ir veiksmų istorija. Nenaudoti išgalvotų pajamų grafiko skaičių.
- Nereikalingi milžiniški landing page tekstai ir dekoratyvūs dashboard elementai. Veiksmai turi būti aiškūs.
- Išlaikyti MVC / Razor ir esamą Bootstrap, pridėti savą CSS. Paprastas JS ten, kur reikia dialogų, filtrų ar API rakto kopijavimo. Jokio privalomo Node build pipeline.
- Mobilus išdėstymas, klaviatūros fokusas, klaidų pranešimai, tuščios būsenos, neaktyvių mygtukų priežastys. Kortelių ir lentelių struktūrą naudoti pagal turinį.
- UI anglų kalba; klasės ir metodai anglų kalba. Apmokėjimo vietose trumpai rodyti „Simulated payment — no real charges“. Saugomą naudotojų turinį palikti originalo kalba.

## 5. Kaip dirbti per VS Code

1. Atidaryti tikrą repozitorijos šaknį – aplanką, kuriame yra `.git`, `LicenseManager.Core`, `LicenseManager.Web` ir `Tests`. Failų nepradėti kopijuoti į antrą atsitiktinį projektą.
2. Patikrinti `git status`; savo neįrašytus pakeitimus peržiūrėti ir išsaugoti atskiru commit. Duomenų bazę ir privačius failus nukopijuoti į atsarginį vietinį aplanką už Git ribų. Slaptažodžių ir DB į Git nedėti.
3. Iš švarios / išsaugotos būsenos sukurti šaką `feature/creatorvault-expansion`. Jei ji jau egzistuoja – jos netrinti.
4. Šį planą įdėti į `docs/CODEX_PLANAS.md`, o CSV – į `docs/planned-endpoints.csv`. Tada į Codex įklijuoti promptą 0.
5. Užbaigus promptą 0 pradėti naują Codex užduotį / pokalbį, kad būtų perskaitytas naujas AGENTS.md. Kiekvieną vėlesnį promptą siųsti atskirai, eilės tvarka. Nereikia viso plano siųsti kaip vienos milžiniškos įgyvendinimo užduoties.
6. Kiekvienas etapas turi baigtis veikiančia funkcija, build, aktualiais testais, atnaujintu `docs/STATUS.md` ir keliais naršyklės patikrinimo žingsniais. Žymėti „nepatikrinta“, jeigu komandos realiai nepaleistos.
7. Pačiam atidaryti svetainę ir atlikti nurodytus veiksmus. Po sėkmingo patikrinimo daryti atskirą commit, tada tęsti.
8. Jeigu pasirodo klaida – naudoti remonto promptą šio dokumento pabaigoje ir jos neslėpti kitais moduliais.

Pagrindinės komandos iš repozitorijos šaknies (PowerShell):

```powershell
git status
git switch -c feature/creatorvault-expansion
dotnet --list-sdks
dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj
dotnet test .\Tests\LicenseManager.Tests.csproj
dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj
```

Neleisti Codex automatiškai vykdyti `git reset --hard`, `git clean -fd`, trinti esamos SQLite bazės ar perrašyti ankstesnių migracijų. Naujus schemos pakeitimus įgyvendinti naujomis migracijomis ir pritaikyti vietinei bazei po atsarginės kopijos. Jei senus duomenis reikia papildyti, rašyti aiškų backfill.

## 6. Promptas 0 – nuolatinės taisyklės ir pradinė patikra

```text
Dirbk su šiuo esamu .NET projektu. Esu pradedantysis, tačiau dėstytojas leido naudoti AI ir reikalauja gerokai daugiau veikiančio C# funkcionalumo. Tikslas – pilna skaitmeninių produktų pardavimo, licencijų ir atsisiuntimų platforma, planuojant daugiau nei 5000 naudojamų C# kodo eilučių be testų ir sugeneruoto kodo.

Perskaityk docs/CODEX_PLANAS.md, docs/planned-endpoints.csv, visus esamus AGENTS.md ir kodą. Mano neužbaigtas taškas – pirkimo paslaugos registravimas LicenseManager.Web/Program.cs. Dabartinę vietinę būseną laikyk svarbesne už dokumento seno commit aprašą.

Šiame etape:
1. Patikrink Git būseną ir SDK, build bei esamus testus. Netaisyk nesusijusio kodo ir nepriskirk mano pakeitimų sau.
2. Sukurk arba prasmingai papildyk šakninį AGENTS.md. Išsaugok esamas taikomas instrukcijas. Įrašyk žemiau pateiktas projekto darbo taisykles.
3. Sukurk docs/STATUS.md su atlikta / nebaigta / planuojama būsenomis ir docs/DECISIONS.md pagrįstiems sprendimams.
4. docs/BASELINE.md užrašyk realią funkcijų, C# apimties ir action metodų būseną. Testus ir migracijas pateik atskirai. Jei matavimas apytikslis, taip ir parašyk.

AGENTS.md taisyklės:
- Išlaikyk .NET 10, MVC/Razor, EF Core, SQLite ir Identity; saugok dabartinius duomenis ir veikiančias funkcijas. Naujas priklausomybes dėk tik konkrečiam poreikiui, neperkurk į React ar mikroservisus.
- Jokio kodo kiekiui skirtų dubliavimų, neveikiančių endpointų, tuščių paslaugų, nenaudojamų DTO ar blanket Identity scaffolding. Į 5000 neįeina Tests, Migrations, ModelSnapshot, obj/bin, generated failai, konsolinis prototipas, tools, HTML/Razor/CSS/JS, komentarai ir tuščios eilutės.
- Įgyvendink tik aktyvų etapą nuo modelio iki veikiančio UI. Nestok vien ties planu ar kodo pavyzdžiais. Nedirbk lygiagrečiai prie kito etapo toje pačioje šakoje.
- Verslo taisyklės paslaugose / Core; ploni valdikliai. Nenaudok generic repository virš EF Core vien dėl architektūros.
- Serveris nustato naudotoją, kainas ir teises. Kiekvienam privačiam objektui tikrink savininką; Admin veiksmams tikrink rolę. POST formoms CSRF apsauga; GET nenaudok administravimo pakeitimams.
- Privačių ZIP nedėk į wwwroot; jų pavadinimų ir kelių nepriimk kaip patikimų iš kliento. Slaptažodžių, tikrų asmens duomenų ir paslapčių nedėk į Git ar logus.
- Laikai saugomi UTC, sumoms nenaudok double. Visoms naudotojo valdomoms kolekcijoms filtrai, ribotas puslapiavimas ir serverio validacija. Atsakymuose neatskleisk kitų klientų duomenų.
- Jokio DB trynimo, reset --hard, clean -fd ar senų migracijų perrašymo. Naujos migracijos; esamų duomenų backfill, kai reikia.
- Po etapo paleisk Web build ir aktualius testus; svarbioms DB / teisių / lygiagretumo taisyklėms SQLite integraciniai testai. Nepranešk apie nepaleistus testus kaip sėkmingus.
- Atnaujink STATUS, realių endpointų inventorių ir sprendimus. Pabaigoje: ką pakeitei, kokiuose failuose, ką išbandei, kaip man patikrinti naršyklėje ir 3–5 sakiniai paprastu lietuvišku paaiškinimu.
- Be atskiro nurodymo nepushink ir nemergink. Commit darau po savo patikrinimo.

Šiame etape dar nepradėk kitų funkcijų įgyvendinimo. Pabaigoje nurodyk, ką reikia padaryti prieš promptą 1.
```

## 7. Promptas 1 – tęsti nuo nuotraukos 7 punkto ir užbaigti pirkimą

```text
Perskaityk AGENTS.md, docs/CODEX_PLANAS.md ir docs/STATUS.md. Įgyvendink tik pirmą veikiantį pirkimo scenarijų, tęsiant nuo neužbaigto paslaugos registravimo Program.cs.

1. Jei PurchaseService.cs vis dar ViewModels aplanke, perkelk į LicenseManager.Web/Services išsaugodamas namespace ir veikimą. Nedaryk antros jo kopijos.
2. LicenseManager.Web/Program.cs pridėk using LicenseManager.Web.Services ir prieš builder.Build() užregistruok builder.Services.AddScoped<IPurchaseService, PurchaseService>();. Patikrink, ar nėra jau įgyvendinta vietoje.
3. Sukurk OrdersController ir LicensesController, Checkout ir Order Details puslapius bei Mano licencijų sąrašą. Pridėk veikiančias navigacijos ir pirkimo nuorodas. Šiame etape pirkimas dar vienam produktui; krepšelis atsiras vėliau.
4. GET atidaro peržiūrą; POST sukuria Pending užsakymą; POST imituoja apmokėjimą arba atšaukimą. Prisijungęs klientas ID gaunamas iš Identity, ne iš formos. Kaina paimama iš DB. Neprisijungus nukreipiama prisijungti.
5. Vienas sėkmingas apmokėjimas kiekvienai OrderItem išduoda tik vieną License. Pakartotas POST grąžina esamą rezultatą, nepakeičia rakto ir nesukuria dublių. Užsakymo būsena ir licencijos išsaugomos atominiu būdu. Paid ir Cancelled neperjungiami atgal.
6. Esamas concurrency catch nėra pakankamas: sukonfigūruok SQLite tinkamą concurrency apsaugą (pvz. PaymentStatus token ir unikalų OrderItemId indeksą), išnagrinėk pay/pay ir pay/cancel konfliktus; pridėk naują migraciją, jei schema keičiasi. Neimituok SQL Server rowversion SQLite bazei.
7. Kito kliento order ar license ID neduoda prieigos. Visiems keičiantiems MVC veiksmams antiforgery.

Pridėk aktualius integracinius testus su SQLite ir Web nuoroda Tests projekte, jei reikia. Patikrink pirkimą, atšaukimą, pakartojimą ir du skirtingus naudotojus. UI aiškiai užrašyk „Mokėjimo imitacija – tikri pinigai nenuskaitomi“.

Build, testai, STATUS ir konkretūs naršyklės žingsniai privalomi. Toliau krepšelio dar nedaryk.
```

## 8. Promptas 2 – UI pagrindas ir vieninga navigacija

```text
Perskaityk AGENTS ir STATUS. Sukurk CreatorVault UI pagrindą ant veikiančio MVC projekto, išsaugodamas funkcijas. Tai grafito #0B0F14 ir violetinio #8B5CF6 akcento kūrybinių resursų platforma. UI anglų kalba, prieinamas kontrastas.

Sukurk vieningus spalvų, tarpų, tipografijos ir formų CSS kintamuosius. Atnaujink bendrą Layout, prisijungimo nuorodas, katalogą, produkto kūrimo formą, checkout, užsakymo ir mano licencijų puslapius. Naudok esamą Bootstrap ir savą CSS, nepridėk React / Tailwind / Node build poreikio. Administratoriui paruošk bendrą atskirą layout ir šoninę navigaciją, bet nerodyk neveikiančių modulių kaip veikiančių.

Reikia aiškių būsenų žymų, tuščių sąrašų, sėkmės / klaidų pranešimų, patvirtinimo dialogų pavojingiems veiksmams, veikiančio klaviatūros fokuso ir mobilios navigacijos. Ikonos tik su suprantamais label / aria-label. Jokio išgalvoto pajamų dashboard.

Nekeisk serverio autorizacijos ir nekalk CSS į C# eilučių ataskaitą. Patikrink desktop ir mobilų išdėstymą prieinamomis naršyklės priemonėmis; jei automatinės naršyklės neturi, pateik tikslų rankinės patikros sąrašą, nepaskelbk nepadaryto screenshot patikrinimo. Build ir login / logout / purchase regresijos patikra.
```

## 9. Promptas 3 – audito pagrindas

```text
Perskaityk AGENTS ir STATUS. Sukurk naudojamą administratoriaus audito pagrindą prieš pridedant naujus administravimo veiksmus.

AuditEntry turi ActorUserId, veiksmo kodą, EntityType/Id, UTC laiką, priežastį, saugią prieš / po reikšmių santrauką ir CorrelationId. Niekada nefiksuok password, auth token, pilno LicenseKey ar API paslapties. Auditas nekintamas per UI; nėra jo redagavimo ar trynimo endpointų.

Sukurk AuditService, EF konfigūraciją, naują migraciją ir Admin audito sąrašo puslapį su filtrais bei ribotu puslapiavimu. Prijunk bent esamą produkto sukūrimą ir administratoriaus rolės priskyrimą. Business pakeitimas ir jam būtinas audito įrašas turi būti išsaugomi vienoje DB transakcijoje / SaveChanges vienete, ne dviem nepriklausomais commitais. Užtikrink, kad CLI AdminSetup ir Web naudojimas iš tiesų turi actor kontekstą ar aiškią system kilmę.

Valdikliai negali priimti ActorUserId kaip patikimos formos reikšmės. Admin rolė tikrinama serveryje. Užregistruok paslaugą ir atnaujink vėlesnių etapų naudojimo instrukciją. Patikrink audito sukūrimą ir tai, kad klientas negali jo peržiūrėti.
```

## 10. Promptas 4 – išplėstas katalogas ir administravimas

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Catalog, AdminProducts ir Categories modulius pagal planuojamų endpointų CSV. Atskirame Areas/Admin naudok tik Admin leidžiamus valdiklius ir veikiančius Razor puslapius.

Produktui reikia Description, CategoryId, tipų / žymų, AE suderinamumo teksto arba intervalo, RequiredPlugins, viršelio nuorodos / saugaus viešo paveikslėlio ir archyvavimo būsenos. Kategorijos kuriamos, pervadinamos ir archyvuojamos. Produktai kuriami, redaguojami, archyvuojami ir atkuriami. Netrink įsigytų produktų ar užsakymo istorijos.

Viešas katalogas ir produkto puslapis: q paieška, kategorija, suderinamumas, rikiavimas, puslapiavimas; leistinų sort reikšmių sąrašas ir pageSize <= 100. Filtruok DB prieš ToList, nekrauk viso katalogo. Viešai archyvuoti produktai neperkeliami į naują krepšelį; senų teisėtų licencijų istorija išlieka. Panaikink ankstesnio Create dubliavimą – perkelk veikimą į Admin vietą ir atnaujink nuorodas.

Esamus produktus saugiai papildyk migracija / backfill. Naujos formos su serverio validacija ir saugiais ViewModel, ne tiesioginis jautrių Entity binding. Prijunk auditą. Produktų turinį rodyk kaip užkoduotą tekstą; jokio vartotojo HTML per Html.Raw.

Patikrink paiešką, filtrus, blogą įvestį, archyvavimą, teises. Atnaujink UI ir testus.
```

## 11. Promptas 5 – produktų failai ir versijos

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Releases modulį: tikras ZIP įkėlimas, versijų juodraščiai, redagavimas, paskelbimas ir archyvavimas. Viešai prieinama tik paskelbtų versijų istorija be fizinių kelių.

ProductRelease turi ProductId, VersionLabel (unikali produktui), Changelog, būseną, CreatedAtUtc / PublishedAtUtc, StorageKey, originalų rodomą pavadinimą, SizeBytes ir SHA-256. Įkeliami tik ZIP, max dydis konfigūruojamas (demo pradžiai 100 MB); tikrink serverio ir užklausos ribas. Įkėlimo plėtinio / turinio signatūros tikrinimas nėra teiginys, kad failas neturi virusų. ZIP neišpakuok ir jo turinio nevykdyk.

IFileStorage ir LocalFileStorage registruok per DI. Privati failų saugykla konfigūruojama už wwwroot ir pageidautina už repozitorijos / aplikacijos medžio; kelias iš serverio nustatymo, failo StorageKey generuojamas serverio. Originaliu pavadinimu failo kelio neformuok. Skaityk / rašyk srautais, nenaudok viso ZIP byte[] atmintyje. Paskelbtos versijos ZIP nekeičiamas – naujam failui nauja versija.

Suderink DB ir disko klaidų elgseną: laikinas failas, saugus pervadinimas, kompensacinis išvalymas nesėkmės atveju, jokio tariamo bendro filesystem ir DB ACID. Versijos be egzistuojančio failo negalima paskelbti. Kopijuoti tikrus komercinius failus į repo nereikia; demonstracijai generuok mažus nepavojingus ZIP vietoje.

Įkelto ZIP negalima pasiekti per statinį URL. Mokamą atsisiuntimą įgyvendins kitas etapas. Auditą, validaciją, migracijas ir įkėlimo UI įgyvendink dabar; testuok su laikinu katalogu.
```

## 12. Promptas 6 – licencijų planai ir administratoriaus veiksmai

```text
Perskaityk AGENTS ir STATUS. Įgyvendink LicensePlans ir AdminLicenses modulius, taip pat praplėsk kliento licencijos detalų puslapį.

LicensePlan nustato pavadinimą, numatytą download limitą ir neprivalomą galiojimo dienų skaičių. Produktas turi numatytą planą. Kuriama License pasiima taisyklių kopiją; plano pakeitimas nekeičia jau išduotų licencijų. Pagal dabartinę taisyklę DownloadLimit=0 reiškia nulį atsisiuntimų, ne neribotą naudojimą. ExpiresAtUtc null reiškia be galiojimo pabaigos. Senos licencijos išlieka veikiančios po migracijos.

Administratorius ieško ir filtruoja licencijas, peržiūri istoriją, sustabdo / aktyvuoja su priežastimi, atstato skaitiklį, keičia limitą / galiojimą ir atlieka ribotą masinį suspend / activate (max 100 pasirinktų ID, viena aiški rezultatų ataskaita). Reset išlaiko LicenseKey, statusą ir atsisiuntimų istoriją. Apibrėžk leidimą sumažinti limitą žemiau DownloadCount: neklastok skaitiklio; nauji atsisiuntimai draudžiami, kol taisyklė nepakeista.

Rankinis suteikimas turi kilmę AdminGrant ir audituotą administratoriaus užsakymą, nurodant klientą / produktą ir kainą 0. Išlaikyk License->OrderItem ryšį, nekurk našlaičių. Tai atskiras pagalbos / kompensacijos kelias, ne būtinas normalaus pirkimo patvirtinimas.

Galiojimo logikai naudok testuojamą UTC laikrodį / TimeProvider. Palik arba sąmoningai suderink esamus testus ir konstruktorius; netrink jų dėl nepatogumo. Visus veiksmus audituok. Realios Admin formos, filtrai ir klientui suprantamos atmetimo priežastys privalomos.
```

## 13. Promptas 7 – tikras kontroliuojamas atsisiuntimas

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Downloads modulį kaip pilną vertikalų scenarijų nuo kliento bibliotekos iki realaus privataus ZIP.

1. POST /licenses/{licenseId}/download-tickets su antiforgery tikrina prisijungusį savininką, apmokėtą / leistiną suteikimo kilmę, licencijos aktyvumą, galiojimą, limitą ir produkto versiją. Bilietas savininkui susietas, kriptografiškai atsitiktinis, vienkartinis, galioja 60 sekundžių. Bilieto išdavimas dar nenaudoja kvotos.
2. GET /downloads/{ticket} pakartotinai tikrina tas pačias teises ir paskelbtą nearchyvuotą versiją. Prieš nurašant kvotą įsitikina, kad failą galima atidaryti. DB transakcijoje atomiškai sunaudoja bilietą, sąlygiškai padidina DownloadCount tik jei dar leidžiama ir įrašo auditinę atsisiuntimo užklausą. Sąlygos tikrinimas ir ++ tik C# atmintyje nepakanka dviem lygiagrečioms užklausoms.
3. Aiškiai apibrėžk limitą kaip leidžiamų failo perdavimo pradžių skaičių. Nevadink to patvirtintais pilnais atsisiuntimais. Nutrauktas jau pradėtas perdavimas automatiškai negrąžina limito; klientas gali pateikti atstatymo prašymą. Pranešk apie tai bibliotekoje.
4. Perduok failą srautu. Nenaudok vartotojo pateikto disko kelio. Šiame variante range palaikymą išjunk arba pilnai suderink su kvota; HEAD / cache neturi slapta nurašyti naujo atsisiuntimo. Privatūs atsakymai necache'inami. Pilnų bilietų / raktų nelogink.
5. DownloadAttempt saugo savininko / licencijos / versijos ryšį pagal žinomus duomenis, UTC laiką, RemoteIpAddress ir rezultatą: pvz. TransferStarted, Suspended, Expired, LimitReached, MissingFile, InvalidTicket. Nenaudok nepatikimo X-Forwarded-For kaip tiesos. Jei nėra patikimo license ID, įrašas turi leisti null ir saugų atmetimą.
6. Mano istorija tik savininkui; Admin ataskaitai galimybė filtruoti. Svetimas ID neatskleidžia svetimo produkto ar failo.

Reikalingi SQLite integraciniai testai su dviem nepriklausomais DbContext: paskutinė viena likusi kvota ir dvi vienalaikės užklausos -> daugiausia vienas leidimas; bilieto pakartojimas -> jokio antro nurašymo; missing file -> kvota nekinta; expired / suspended / other user -> failas neperduodamas. Apdorok SQLite užrakinimą / retry ribotai ir neapeik taisyklių.
```

## 14. Promptas 8 – krepšelis ir patikima kainodara

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Cart ir atnaujink Orders scenarijų taip, kad klientas galėtų vienu kartu įsigyti kelis produktus.

Krepšelis saugomas DB konkrečiam prisijungusiam klientui, ne vien proceso atmintyje. Vienas skaitmeninis produktas krepšelyje vieną kartą; quantity valdymo dėl endpointų kiekio nedaryk. Pridėti, pašalinti, peržiūrėti, vėliau pritaikyti / pašalinti kuponą. Suarchyvuotas / neparduodamas produktas negali būti naujai perkamas.

Sukurk PricingService ir aiškų kainos rezultatą. Kainą ir teises ima serveris. Pasirink ir dokumentuok vieningą EUR pinigų saugojimą: preferuok sveikus centus DB, jei reikia SQLite rikiavimo / agregavimo; atvaizdavimui ir įvesties konversijai decimal, jokio double. Migracijoje išsaugok dabartinių kainų reikšmes ir suderink jau naudojamus Product API, testus ir LINQ projekcijas. Nekurk seno / naujo kainų laukų, kurie gali tyliai išsiskirti.

Sukuriant užsakymą įrašomos produktų pavadinimų, kainų ir taikytų licencijų taisyklių kopijos. Klientui parodoma konkretaus Pending order suma; vėlesnis kainų pakeitimas nekeičia jo istorijos. Jei verslo taisyklė reikalauja perskaičiuoti, sukurk naują patvirtinimą, nekeisk jau priimtos sumos tyliai.

Vienas checkout POST su idempotency raktu nesukuria dviejų užsakymų pakartojus tą patį pateikimą. Po sėkmingo apmokėjimo krepšelis išvalomas saugiai; pasikartojantis apmokėjimas neištrina jau vėliau įdėtų prekių. Kelioms užsakymo eilutėms išduodamos atskiros licencijos vienu atominiu veiksmu.

Atnaujink UI, serverio validaciją, ownership patikras ir kainų / dvigubo POST testus. Išsaugok arba aiškiai pakeisk ankstesnį vieno produkto pirkimo kelią, nepalik dviejų skirtingų kainodaros implementacijų.
```

## 15. Promptas 9 – nuolaidų kuponai

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Coupons modulį ir prijunk jį prie esamo PricingService, krepšelio ir apmokėjimo.

Kuponas: normalizuotas unikalus kodas, procentinė arba fiksuota EUR nuolaida, aktyvumas, pradžios / pabaigos UTC datos, minimali suma, globalus ir vieno kliento panaudojimų limitas, pasirenkamas produkto / kategorijos apribojimas. Vienu pirkimu vienas kuponas, nuolaida neviršija tinkamų produktų sumos. Tikslus centų apvalinimas ir sumų invariantai.

Administratorius kuria, redaguoja, įjungia ir išjungia per tikrus puslapius; veiksmai audituojami. Klientui aiški netinkamo kodo priežastis, ne exception stack trace. Užsakymas saugo realiai pritaikytos nuolaidos kopiją. Esamos apmokėtos sumos nesikeičia redaguojant kuponą.

Panaudojimas sunaudojamas tik sėkmingai apmokant. Pending užsakymui nuolaida laikoma pasiūlymu, kurį mokėjimo metu būtina pakartotinai patikrinti. Jei limitas baigėsi, neapmokėk už kitą sumą automatiškai – paprašyk peržiūrėti naują pasiūlymą. Dvi lygiagrečios paskutinio kupono panaudojimo užklausos negali abi viršyti limito. Kupono panaudojimas, apmokėjimas ir licencijų išdavimas vienoje transakcijoje; pakartotas payment nenaudoja kupono antrą kartą.

Pridėk prasmingus taisyklių bei SQLite integracinius testus. Nerašyk papildomos atskiros akcijų sistemos, kol šis scenarijus neveikia.
```

## 16. Promptas 10 – klientai ir teisės

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Customers modulį su Admin klientų paieška, puslapiavimu ir detaliu puslapiu: užsakymai, licencijos, užklausos ir audituoti veiksmai.

Naudok Identity UserManager / RoleManager; nekopijuok jų slaptažodžių saugojimo logikos. Admin gali blokuoti / atblokuoti paskyrą ir keisti Admin / Client teises, tačiau negali netyčia pašalinti paskutinio aktyvaus administratoriaus ar pats sau atimti visos prieigos. Patikrink šias taisykles ir lygiagrečiu atveju, ne vien paslėpk mygtuką.

Blokavimas turi sustabdyti ir esamų sesijų bei API raktų naudojimą per bendrą aktyvaus naudotojo patikrą arba aiškų session invalidation sprendimą, ne vien uždrausti kitą login. Atsisiuntimas taip pat tikrina naudotojo būseną. Naudotojo identitetą imk iš serverio konteksto, o pakeičiamą UserId autorizuok. Neišvesk password hash, security stamp ar raktų.

Auditas su priežastimi; navigacija tik Admin, serverio apsauga visiems veiksmams. Šiame etape nedaryk naujos slaptažodžių atstatymo sistemos – išlaikyk esamą Identity.
```

## 17. Promptas 11 – pagalbos užklausos ir download reset prašymai

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Support ir AdminSupport kaip veikiančią klientų aptarnavimo sistemą.

SupportTicket: savininkas, tema, tipas General / DownloadReset, susieta savo licencija jei reikalinga, būsena Open / WaitingForCustomer / Resolved / Closed, UTC laikai. SupportMessage: autorius, laikas, riboto ilgio tekstas. Paprastas tekstas, saugiai užkoduotas; failų priedų šiame etape nereikia.

Klientas gali sukurti, matyti tik savo pokalbius, atsakyti ir uždaryti. Admin mato filtruotą bendrą eilę, pokalbį, atsako ir keičia leistiną būseną. Puslapiavimas žinutėms / sąrašams. Tiesiog pakeitus ID svetimas pokalbis neprieinamas.

Pasiektą download limitą klientas gali prašyti atstatyti su priežastimi. Negalima kurti daug vienu metu laukiančių prašymų tai pačiai licencijai. Admin vienu veiksmu patvirtina arba atmeta. Patvirtinimas vieną kartą per request iškviečia bendrą licencijų paslaugą, atstato skaitiklį, palieka raktą ir visą istoriją, užrašo auditą ir request sprendimą. Pakartotas / lygiagretus patvirtinimas negali antrą kartą atstatyti po pirmojo patvirtinimo jau panaudotų atsisiuntimų. Sprendimas ir reset vienoje DB transakcijoje.

Pridėk mygtuką Mano licencijos puslapyje, Admin eilę ir testus svarbiausiems teisių bei pakartojimo scenarijams.
```

## 18. Promptas 12 – vidiniai pranešimai

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Notifications modulį: duomenų bazėje saugomi savininko pranešimai, neskaitytų kiekis navigacijoje, sąrašas, vieno ir visų savo pranešimų pažymėjimas perskaitytais.

Pranešimai iš tikrų veiksmų: sėkmingas apmokėjimas, paskelbta nauja mano turimo produkto versija, licencijos sustabdymas / atstatymas, administratoriaus atsakymas į mano užklausą. Nepranešinėk klientui apie kiekvieną jo paties veiksmą be vertės. Nuorodos tik į vietinius autorizuojamus puslapius, jokio savininko tikrinimo apėjimo.

Įrašyk pranešimą kartu su verslo transakcija arba naudok patikimą DB outbox, jei iš tiesų reikia atskirto siuntimo. Nekviesk notification paslaugos taip, kad ji slapta atliktų ankstyvą SaveChanges ir dalinai užbaigtų pirkimą. Unikalus event / recipient raktas saugo nuo pasikartojimų. Naujos versijos atveju vienam naudotojui vienas pranešimas, net jei jis turi kelias licencijas.

SMTP, SMS ir mokamos integracijos nebūtinos. Pranešimų puslapis turi iš tiesų veikti su DB duomenimis, ne tik būti UI maketas. Pridėk testus ownership ir deduplikavimui.
```

## 19. Promptas 13 – pirkėjų atsiliepimai

```text
Perskaityk AGENTS ir STATUS. Įgyvendink Reviews ir AdminReviews.

Atsiliepimą produktui gali pateikti tik prisijungęs klientas, turintis apmokėto užsakymo eilutę tam produktui. AdminGrant vienas pats nėra patvirtinto pirkimo įrodymas. Įvertinimas 1–5, riboto ilgio tekstas, UTC laikas; vienas aktyvus atsiliepimas produktui ir klientui, užtikrinta DB. Klientas redaguoja / pašalina tik savo.

Naujas ir redaguotas atsiliepimas laukia moderavimo. Admin patvirtina / atmeta su priežastimi, audituoja veiksmą. Viešai matomi ir vidurkiui / kiekiui naudojami tik patvirtinti nepašalinti atsiliepimai. Admin valdymas neredaguoja kliento teksto tyliai.

Produkto puslapyje realūs įvertinimai ir pirkėjo forma; Admin moderavimo eilė su filtrais. Nepirkėjas / svetimas review ID / netinkamas rating / pakartotas POST testuojami. Nenaudok fiktyvių rating skaičių viršeliuose.
```

## 20. Promptas 14 – API raktai ir integracijų API

```text
Perskaityk AGENTS ir STATUS. Įgyvendink ApiKeys ir IntegrationApi modulius. Tikslas – leisti klientui ribotai gauti savo užsakymus / licencijas ir tikrinti savo licenciją iš išorinės integracijos, ne suteikti bendrą Admin API.

API raktas kriptografiškai atsitiktinis, turi identifikacinį prefix, pavadinimą, savininką, scopes, galiojimą, last-used laiką ir atšaukimo būseną. Pilną paslaptį parodyk tik sukūrimo metu; DB laikyk SHA-256 paslapties hash ir safe metadata. Priimk Authorization header, ne query string. Raktų / pilnų licencijos raktų nelogink. Savininkas mato tik savo raktų metadata ir gali atšaukti.

API: GET /api/v1/catalog viešai; GET /api/v1/licenses su licenses:read; POST /api/v1/licenses/validate su licenses:validate ir licenseKey JSON body; GET /api/v1/orders su orders:read. Kiekvienas privatus API request siejamas su rakto savininku. Jokio savavališko clientId iš JSON / query. Validate svetimam / neegzistuojančiam raktui minimalus vienodas atsakymas be kito kliento duomenų. Tai serverio teisės patikra, ne offline DRM AE failams.

Naudok aiškią atskirą API-key autentifikavimo schemą ir authorization policies, ne savadarbį kiekvieno valdiklio if. API nepriima cookie-only prisijungimo kaip pakaitalo rakto tikrinimui. Cookie paremti settings POST išlaiko CSRF. API ribok užklausų dažnį pagal autentifikuotą raktą / klientą, klaidoms standartizuoti ProblemDetails ir HTTP 401/403/404/429 pagal prasmę. Rate limiter šiame vieno serverio variante gali būti proceso atmintyje, nevadink jo paskirstytu.

API naudoja tas pačias paslaugų taisykles, ribotą puslapiavimą ir realią DB. Blokuoto savininko ar atšauktas / expired / nepakankamo scope raktas neveikia. Sukurk .http užklausų pavyzdžius be tikrų paslapčių ir aktualius integracinius testus.
```

## 21. Promptas 15 – ataskaitos ir administratoriaus dashboard

```text
Perskaityk AGENTS ir STATUS. Užbaik Reports modulį ir Admin dashboard. Duomenys tik iš tikros DB, ne statiniai dekoratyvūs skaičiai.

Dashboard: apmokėtų užsakymų suma, užsakymų kiekis, aktyvios / sustabdytos / pasibaigusios licencijos, leidžiamų failo perdavimo pradžių ir atmetimų kiekis, atviros pagalbos užklausos. Pajamas aiškiai žymėk kaip demonstracines apmokėjimo imitacijos sumas; AdminGrant 0 EUR nesuskaičiuok kaip įprasto pardavimo. Išvados nerodo pilnai gautų failų skaičiaus, jeigu matuojama tik perdavimo pradžia.

Ataskaitose laikotarpis, produktas, būsenos, populiariausi produktai ir atmetimo priežastys. Intervalas nuo įskaitytinai iki neįskaitytinai pagal dokumentuotą laiko juostą; UTC DB. Filtrai vienodi HTML, grafikų duomenims ir CSV. Sumos sveikais centais / decimal; SQLite palaikomos serverio agregacijos, jokio visų įrašų ToList dėl paprastumo.

CSV eksportas su stabiliomis antraštėmis, aiškiu UTF-8 ir skaičių formatu, korektišku kabučių / eilučių escape ir spreadsheet formula injection apsauga vartotojo laukams. Ribok maksimalų eksportuojamą laikotarpį ar eilučių kiekį. CSV negali turėti password, paslapčių, pilnų raktų ar nereikalingų IP. UI ir parsisiuntimui tik Admin.

Vizualiai užbaik tikrų rodiklių dashboard, filtrų lenteles ir tamsią navigaciją. Jei naudoji grafiką, jis gauna apskaičiuotus duomenis. Palygink žinomo mažo demo rinkinio sumas su rankiniu rezultatu ir testuok tuščią intervalą / ribines datas.
```

## 22. Promptas 16 – demonstraciniai duomenys, pilnas UI ir regresija

```text
Perskaityk AGENTS ir STATUS. Užbaik visų įgyvendintų puslapių CreatorVault UI ir paruošk atkuriamą demonstraciją.

Sutvarkyk bendrus Layout / Admin Layout, produktų viršelius, bibliotekos korteles, checkout, versijų istoriją, pagalbą, pranešimus, atsiliepimus, API raktų nustatymus ir ataskaitas. Mobilus vaizdas, klaviatūra, kontrastas, aiškūs išjungti veiksmai, tuščios būsenos ir serverio klaidų pateikimas. Jokio neveikiančio „Coming soon“ už pagrindinių funkcijų pakaitalą. Esamų mygtukų ir endpointų neprarask dizaino metu.

Sukurk tik Development aplinkoje aiškia CLI komanda paleidžiamą idempotentinį demo seed: Admin, 2 klientai, apie 12 produktų, kelios kategorijos, bent 2 produkto versijos, nuolaidos, įvairios užsakymų / licencijų / užklausų būsenos. Slaptažodžiai per User Secrets / env, ne repozitorijoje. Naudok UserManager paskyroms. Seed neturi perrašyti realių įrašų ar vis iš naujo keisti slaptažodžių. Jokio DateTime.Now / random Guid modelio HasData, kuris sukelia naujus pending model changes kiekvieną kartą.

Maži demo ZIP generuojami vietinėje privačioje saugykloje, į Git nededami; demonstruojama tikrų failų kontrolė. Viešiems viršeliams naudok leistinus vietinius pavyzdžius / neutralius placeholder, ne tikrus komercinius failus be poreikio.

Atlik visą scenarijų: katalogas -> krepšelis -> kuponas -> imituotas mokėjimas -> licencijos -> tikras failas -> limito atmetimas -> reset prašymas -> Admin patvirtinimas -> naujas leidimas. Antras klientas neturi pirmojo duomenų. Patikrink blokavimą, failo dingimą, pakartotą payment ir bilietą. Jei browser automation neprieinama, pateik išsamų rankinį sąrašą ir nevadink jo įvykdytu.

Atnaujink README su paleidimu, migracijomis, User Secrets pavyzdžiais be paslapčių, demo seed, testais ir ribotumais. docs/DEMO.md paruošk 7 minučių demonstravimą, susietą su svarbiausiais C# failais.
```

## 23. Promptas 17 – faktinė C# ir endpointų ataskaita

```text
Perskaityk AGENTS ir STATUS. Šiame etape tiksliai pamatuok rezultatą, sutvarkyk spragas ir paruošk patikrinamą apimties ataskaitą.

1. Sukurk atkuriamą matavimo priemonę tools kataloge (jos kodo į kvotą neįtraukti). Jei tinkamas įrankis jau yra aplinkoje, panaudok jį; kitu atveju galima maža Roslyn pagrįsta priemonė. Nenaudok primityvaus regex, kuris string viduje esantį // palaiko komentaru. Matuok tik naudojamus .cs iš Core ir Web; Tests, Migrations, ModelSnapshot, obj/bin, generated, scaffolded Identity, tools ir seną console atmesk. Pateik visus fizinius, netuščius ir be komentarų likusius C# eilučių skaičius, atskirai šabloninį / DTO / verslo kodą. Skaičiavimo metodą aiškiai aprašyk; formatavimo skliaustai nėra papildoma funkcija.
2. Iš ASP.NET action descriptor / endpoint metadata ištrauk įgyvendintus HTTP metodus ir maršrutus, rolę / policy, controller/action ir modulį. Tradicinio MVC pattern automatiškai nelaikyk šimtais funkcijų. GET ir POST atskirai, Identity / static / aliases atskirai. Pridėk diagnostinį CLI eksportą tik Development režimu arba testinį introspection įrankį, o ne viešą slaptų maršrutų katalogą.
3. Palygink su docs/planned-endpoints.csv. Kiekvienai neįgyvendintai funkcijai įvardyk tikrą spragą. Nesakyk „92 padaryti“, jei realiai tiek nėra. UI veiksmai turi turėti tikrus endpointus ir taisykles.
4. Jei realus C# kiekis mažesnis nei 5001, nedaugink kodo. Pirmiausia užbaik praleistas suplanuotas taisykles, validaciją, filtrus, transakcijas ir susietus UI veiksmus. Jei planas pilnai įgyvendintas ir vis tiek trumpesnis, papildomai įgyvendink produkto rinkinių modulį pagal kitą dokumento skyrių. Užrašyk, kodėl tai suteikia vertės. Po papildymo pamatuok iš naujo. Jei net ir tada riba nepasiekta, pateik realų rezultatą ir konkrečių prasmingų spragų sąrašą, o ne melagingą atitiktį.
5. Paleisk build ir visus testus; užfiksuok realias išvadas. docs/FINAL_REPORT.md: funkcijos, endpointai, LOC pagal failus / modulius, automatinių ir rankinių patikrų rezultatai, ribotumai ir pristatymui tinkami pagrindiniai C# sprendimai. Testų C# neįtraukti į pagrindinę sumą.

Neskaičiuok CSS/Razor kaip C#, nepadaryk šimtų bereikalingų property vien tik ribai pasiekti ir neperrašyk gerai veikiančio kodo į ilgesnę formą. Galutinį kiekį turi patvirtinti priemonės išvestis, ne tavo numanomas įvertinimas.
```

### Prasmingas papildomas modulis, jei jo reikia

Produktų rinkiniai: administratorius sukuria / redaguoja / archyvuoja rinkinį iš kelių produktų, nustato jo kainą; klientas įdeda rinkinį į krepšelį. Checkout išsaugo rinkinio pavadinimo, kainos ir komponentų kopiją; kainos paskirstymas centais tikslus; pasikartojantys produktai iš kelių rinkinių turi aiškią taisyklę ir neparduodami du kartus tyliai. Apmokėjimas išduoda teisę kiekvienam įtrauktam produktui. Vėlesnis rinkinio pakeitimas nekeičia senų pirkimų. Viešas rinkinio puslapis ir Admin valdymo UI, nuolaidų taisyklės bei testai. Orientacinė papildoma apimtis 400–700 C# eilučių, tačiau ir tai tik planavimo įvertis. Nauji realūs endpointai pridedami prie inventoriaus, ne prie senos 92 sumos kaip tariamai buvę nuo pradžių.

## 24. Remonto promptas

```text
Perskaityk AGENTS.md ir docs/STATUS.md. Po paskutinio etapo neveikia šis konkretus scenarijus:
[įrašau veiksmus ir visą klaidos tekstą]

Pirmiausia atkurk problemą ir nustatyk priežastį. Pataisyk ją nepašalindamas funkcijų, autorizacijos, antiforgery, testų ar duomenų. Nepradėk kito modulio. Pridėk regresijos testą, jei tai verslo / DB / teisių klaida. Paleisk aktualias komandas. Pabaigoje paaiškink, kas buvo blogai, ką pakeitei ir kaip patikrinti. Jei negali paleisti, aiškiai pasakyk; klaidų neslėpk warning išjungimu ar tuščiu catch.
```

## 25. Kada galima sakyti, kad darbas pabaigtas

- Švariame naujame checkout galima atkurti DB naujomis migracijomis ir demo duomenimis pagal README.
- Veikia visas pirkimo ir atsisiuntimo scenarijus, duomenys išlieka perkrovus procesą.
- Testai tikrina svarbiausias taisykles, ypač savininką, būsenas, pakartojimus ir lygiagretumą; ne tik metodų pavadinimų egzistavimą.
- Kiekvienas deklaruojamas endpointas realiai įgyvendintas; sąrašas paimtas iš programos ir paaiškintos išimtys.
- C# kiekis pamatuotas ir atskirtas nuo testų / migracijų / šablonų / UI. Jei 5000+ nepasiekta, ataskaita to neslepia.
- Pagrindiniai naudotojo veiksmai pasiekiami per sutvarkytą UI; nėra vien „backend jau yra, mygtuką vėliau“.
- Studentas gali paaiškinti 5 scenarijus: pirkimo transakciją, licencijos taisykles, paskutinės kvotos lenktynes, savininko kontrolę ir kupono panaudojimo apsaugą.
- Apmokėjimas aiškiai imituojamas, API nėra offline DRM, perdavimo pradžios nepavadintos pilnai gautais failais. Šios ribos dokumentuotos.

## 26. Šaltiniai ir patikros pagrindas

- Projekto kodas: https://github.com/povilasjurgulis/.NET_project_digital_product_licenses – peržiūrėtas commit e6f8f65 (2026-12-07). Baseline skaičiai iš šio commit vietinės kopijos.
- Codex IDE: https://developers.openai.com/codex/ide/ – darbas esamame VS Code projekte, pakeitimų peržiūra ir Git patikros taškai.
- AGENTS.md: https://developers.openai.com/codex/guides/agents-md/ – nuolatinių projekto instrukcijų perskaitymas.
- ASP.NET Core failai: https://learn.microsoft.com/en-us/aspnet/core/mvc/models/file-uploads?view=aspnetcore-10.0 – serverio dydžio / plėtinio patikros ir serverio generuojami pavadinimai.
- EF Core concurrency: https://learn.microsoft.com/en-us/ef/core/saving/concurrency – token reikia sukonfigūruoti, SQLite neturi SQL Server automatinio rowversion.

Funkcijų, endpointų ir būsimo kodo kiekio intervalai yra šiam projektui sudarytas projektavimo pasiūlymas, ne šaltiniuose pateikti faktai ar dėstytojo patvirtinti kriterijai.
