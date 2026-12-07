# Projekto būsena

Atnaujinta 2026-12-07 (Europe/Vilnius). Atliktas promptas 0: pradinė patikra ir dokumentacija. Promptas 1 dar nepradėtas. Dabartinis kodas ir [BASELINE](BASELINE.md) turi pirmenybę prieš istorinius plano skaičius.

## Atlikta šiame etape

- Perskaitytas planas, 92 planuojamų endpointų CSV, projekto C#, projektų konfigūracija, migracijos ir esami Razor puslapiai. Repo medyje ir patikrintuose tėviniuose aplankuose ankstesnių `AGENTS.md` nerasta; sukurtas šakninis failas su naudotojo taisyklėmis.
- Pradinė šaka: `feature/creatorvault-expansion`; HEAD `e6f8f65`. Prieš darbą buvo tik naudotojo neįtraukti `docs/CODEX_PLANAS.md` ir `docs/planned-endpoints.csv`. Jie nepakeisti ir nelaikomi šio etapo sukurtu turiniu. Sekamų failų pakeitimų pradžioje nebuvo.
- Patikrintas SDK 10.0.401, .NET / ASP.NET Core runtime 10.0.12. Visi keturi projektai taiko `net10.0`; `global.json` ir solution failo nėra.
- `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj`: sėkmingas, 0 klaidų, 0 įspėjimų.
- `dotnet test .\Tests\LicenseManager.Tests.csproj`: 41 praėjo, 0 nepraėjo, 0 praleista. Tai Product ir License Core testai, ne pirkimo ar HTTP integraciniai testai.
- Pakartotinai pamatuota C# apimtis ir sudarytas šaltinio kodo peržiūra pagrįstas [esamų MVC action inventorius](actual-endpoints.csv). Skaičiavimo ribos pateiktos [BASELINE](BASELINE.md).
- SQLite atidaryta tik skaityti (`mode=ro`, `query_only=ON`): yra visų trijų migracijų istorija ir unikalus `Licenses.OrderItemId` indeksas. Migracijos netaikytos, duomenys nekeisti.
- Sukurti `AGENTS.md`, `docs/STATUS.md`, `docs/DECISIONS.md`, `docs/BASELINE.md` ir `docs/actual-endpoints.csv`. C#, Razor, projektų priklausomybės ir migracijos nekeisti. Commit, push ir merge neatlikti.
- Baigiant patikrinti dokumentų UTF-8, vietinės nuorodos ir CSV struktūra; inventoriuje 6 unikalūs action įrašai. `git diff --exit-code` patvirtino, kad sekami failai nepakeisti; DB SHA-256 po paleidimo bandymo sutapo su prieš bandymą užfiksuota reikšme.

## Esamas funkcionalumas ir nebaigti darbai

| Sritis | Būsena | Kas yra / ko trūksta |
|---|---|---|
| Produktų sąrašas | Įgyvendinta kode; HTTP nepatvirtinta | Viešas MVC sąrašas iš SQLite; nėra paieškos, filtrų ar riboto puslapiavimo |
| Produkto pridėjimas | Įgyvendinta kode; forma neišbandyta naršyklėje | GET ir POST tik Admin, CSRF, serverio validacija, išsaugojimas |
| Identity ir Admin | Sukonfigūruota; prisijungimas šiame etape neišbandytas | Standartinė registracija / prisijungimas, POST atsijungimas, Development `--assign-admin` esamai paskyrai |
| Core taisyklės | Yra; Product / License testai praėjo | Product, License, Order, OrderItem ir mokėjimo būsena; Order testų nėra |
| Pirkimo paslauga | Nebaigta integracija | `PurchaseService.cs` dar `ViewModels`, namespace Services; nėra DI registracijos ir kviečiančių valdiklių |
| Užsakymai ir mano licencijos | Nebaigta | Yra EF modelis ir paslaugos metodai; nėra OrdersController / LicensesController, Razor puslapių ir navigacijos |
| Pirkimo lygiagretumas | Nebaigta | Unikalus OrderItemId indeksas jau yra; PaymentStatus nėra concurrency token; pay/pay ir pay/cancel nepatikrinti |
| Privatus ZIP atsisiuntimas | Neįgyvendinta | License klasės skaitiklis dar nėra tikras failo perdavimas |

## Paleidimo bandymo ribotumas

Paleista `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --no-build --launch-profile http`. Procesas paskelbė `http://localhost:5232`, bet agento aplinkoje buvo DPAPI raktų iššifravimo klaidų ir Windows EventLog prieigos klaida (`Cannot open log for source '.NET Runtime'`, `Access is denied`). Pirma GET `/` užklausa baigėsi `RemoteDisconnected`, todėl kitų suplanuotų URL užklausos nebuvo įvykdytos. Procesas sustabdytas. Tai nepavykęs paleistos svetainės patikrinimas, nors build ir Core testai sėkmingi; priežastis matoma šio proceso žurnale, veikimas įprastame naudotojo terminale dar nepatvirtintas. Raktai netrinti, logavimo ar saugumo nustatymai nekeisti.

## Planuojama, tik gavus atitinkamo etapo užduotį

| Promptas | Etapas | Būsena |
|---|---|---|
| 1 | Vieno produkto pirkimas, DI, savininko kontrolė, mokėjimo pakartojimai ir SQLite lygiagretumo testai | Kitas; nepradėtas |
| 2 | CreatorVault UI ir navigacija | Planuojama |
| 3 | Auditas | Planuojama |
| 4 | Katalogas, kategorijos, produkto administravimas | Planuojama |
| 5 | Privatūs failai ir versijos | Planuojama |
| 6 | Licencijų planai ir Admin veiksmai | Planuojama |
| 7 | Kontroliuojamas tikras atsisiuntimas | Planuojama |
| 8 | Krepšelis ir kainodara | Planuojama |
| 9 | Kuponai | Planuojama |
| 10 | Klientai ir teisės | Planuojama |
| 11 | Pagalba ir atsisiuntimų atstatymo prašymai | Planuojama |
| 12 | Vidiniai pranešimai | Planuojama |
| 13 | Pirkėjų atsiliepimai | Planuojama |
| 14 | API raktai ir integracijų API | Planuojama |
| 15 | Ataskaitos ir Admin dashboard | Planuojama |
| 16 | Demonstraciniai duomenys, UI užbaigimas ir regresija | Planuojama |
| 17 | Galutinė veikiančio C# ir endpointų ataskaita | Planuojama |

## Kaip patikrinti naršyklėje ir pasiruošti promptui 1

Šie veiksmai skirti naudotojui; šiame etape jie nebuvo sėkmingai atlikti:

1. Peržiūrėk `git status --short --untracked-files=all`, naujus dokumentus ir savo jau turėtą planą / CSV. Užbaigus savo patikrą išsaugok pasirinktus failus commit; šakos iš naujo kurti nereikia.
2. Prieš keisdamas DB schemą sustabdyk svetainę ir pasidaryk `LicenseManager.Web/licenseManager.db` atsarginę kopiją už Git ribų; jei yra SQLite WAL / SHM failų, naudok nuoseklią SQLite kopiją arba kopijuok tik uždarius visus rašytojus. Šiame etape atsarginė kopija nekurta ir schema nekeista.
3. Iš įprasto savo terminalo projekto šaknyje paleisk `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --launch-profile https`. Pagal dabartinį profilį atidaryk `https://localhost:7001/Products`; galutinį adresą tikrink terminale. HTTP profilis naudoja `http://localhost:5232`. Jei pasikartoja DPAPI / EventLog klaida, pirmiausia išspręsk paleidimo aplinkos problemą atskiru remonto etapu, netrindamas raktų ir DB.
4. Patikrink produktų sąrašą, `/Identity/Account/Login` ir `/Identity/Account/Register`. Su esama savo paskyra patikrink prisijungimą ir atsijungimą. Neprisijungus `/Products/Create` turi prašyti prisijungti; prisijungus be Admin negalima gauti kūrimo formos. Su esamu Admin patikrink formos validaciją ir, jei nori pakeisti savo demo duomenis, naujo produkto išsaugojimą. Naujas įrašas yra realus DB pakeitimas.
5. Užsakymų ir mano licencijų puslapių dabar nėra. Jų atsiradimas ir saugus pirkimas yra prompto 1 rezultatas, ne šio etapo patikros sąlyga.
6. Gavęs veikiančią vietinę pradžią ir išsaugojęs pakeitimus, pateik atskirą promptą 1 iš `CODEX_PLANAS.md`; jis turi remtis šia būsena. SQLite integraciniams testams reikės Web projekto nuorodos. Naują migraciją kurk tik jei reikia schemos pakeitimo: unikalaus OrderItemId indekso jau nereikia kurti antrą kartą.

## Paprastas paaiškinimas

Šis etapas užfiksavo, kas projekte jau yra ir kas dar nebaigta. Kompiliatorius priima programos kodą, o 41 testas patikrina esamas produktų ir licencijų taisykles. Pirkimo paslauga parašyta, tačiau svetainės puslapiai jos dar nekviečia. Kitame etape reikės sujungti pirkimą su prisijungusiu naudotoju, puslapiais ir duomenų baze bei patikrinti pakartotinius ir vienalaikius veiksmus. Prieš tai savo terminale reikia patvirtinti svetainės paleidimą, nes agento aplinkoje jis nebuvo sėkmingas.
