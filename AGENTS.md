# Projekto darbo taisyklės

## Kontekstas ir aktyvus etapas

Tai esamas pradedančiojo .NET projektas, plečiamas į skaitmeninių produktų pardavimo, licencijų ir atsisiuntimų platformą. Prieš darbą perskaityk `docs/CODEX_PLANAS.md`, `docs/STATUS.md`, `docs/DECISIONS.md`, `docs/BASELINE.md`, `docs/planned-endpoints.csv` ir `docs/actual-endpoints.csv`, taip pat visas konkrečiam aplankui taikomas `AGENTS.md` instrukcijas. Dabartinis vietinis kodas svarbesnis už plano seno commit aprašą.

Aktyvų etapą nustato naudotojo užduotis. Promptas 0 yra tik pradinė patikra ir dokumentacija: jame nepradėk pirkimo registravimo ar kitų funkcijų įgyvendinimo. Promptą 1 pradėk tik gavęs atskirą užduotį. Neužregistruota pirkimo paslauga nėra veikiantis pirkimo scenarijus.

Blokas A ir UI atnaujinimas užbaigti bei naudotojo patikrinti. Pagal 2026-12-08 pavedimą visas B blokas (seno plano promptai 8–13) įgyvendintas ir patikrintas kaip nuoseklūs vienos užduoties etapai. Naujausias pavedimas autorizuoja visą C bloką (14–17) po nedidelės currency UI pataisos. Išlaikyk anglišką glaustą UI, tiesioginį My Library atsisiuntimą ir upload → draft → publish eigą; juodraščių automatiškai nepublikuok. Dabartinės patikros / rankinė peržiūra ir ribos STATUS bei AUTONOMOUS_PROGRESS.

C funkcinė apimtis pagal naujausią pavedimą įgyvendinta: API keys / integracijų API, per-currency reports / CSV, Development demo, sąlyginiai bundles ir matavimo tools. Patikrinta 135/135 + tikslinė 3/3 po teksto pataisos, native Edge; tikras konservatyvus LOC 4053 (5001 nepasiekta). C migravimo backup procedūros incidentas ir po-migravimo kopija aiškiai STATUS / FINAL_REPORT. Išlaikyti English UI, savininką, CSRF, key scopes, currency snapshots, bundle overlap / centus, tiesioginį Library ZIP; nepradėti naujos apimties be pavedimo.

2026-12-14 licencijų valdymo pavedimas užbaigtas: stale moderation Revision; plan-bound renewal offers / atskiri Renewal orders / atominis benefits history; CSV preview / explicit confirmation / bendras grant sandoris; lifecycle / TimeProvider reminders / expiry-version supersession; sąlyginė key rotation / revoke-all. Bazė4053→5004 kvalifikuojamos eilutės, be brace-only 3178 → 3934; build 0/0, 154/154, native Edge,141 runtime įrašas. Backup-before ir33 senų lentelių hash po migracijų sėkmingi; senesnis C incidentas istorinis. Naujausi tikri rezultatai STATUS / FINAL_REPORT. Išlaikyti visus šių funkcijų owner/CSRF/revision/currency/transaction kontraktus, English UI; nepradėti naujos apimties be pavedimo.

## Architektūra ir apimtis

- Išlaikyk .NET 10, MVC/Razor, EF Core, SQLite ir Identity; saugok dabartinius duomenis ir veikiančias funkcijas. Naujas priklausomybes dėk tik konkrečiam poreikiui, neperkurk į React ar mikroservisus.
- Jokio kodo kiekiui skirto dubliavimo, neveikiančių endpointų, tuščių paslaugų, nenaudojamų DTO ar blanket Identity scaffolding. Į daugiau nei 5000 naudojamų C# eilučių tikslą neįeina Tests, Migrations, ModelSnapshot, obj/bin, generated failai, konsolinis prototipas, tools, HTML/Razor/CSS/JS, komentarai ir tuščios eilutės. Atskirk kompiliuojamą, bet prie veikiančio scenarijaus neprijungtą kodą; skliaustų eilutės nėra papildomas funkcionalumas.
- Įgyvendink tik aktyvų etapą nuo modelio iki veikiančio UI. Nestok vien ties planu ar kodo pavyzdžiais. Nedirbk lygiagrečiai prie kito etapo toje pačioje šakoje.
- Verslo taisyklės paslaugose / Core; ploni valdikliai. Nenaudok generic repository virš EF Core vien dėl architektūros. MVC ir API turi naudoti tas pačias verslo taisykles.
- Visa naudotojui matoma UI anglų kalba: klientas, Admin, Identity, validacija ir paslaugų pranešimai. Naudok nuoseklų en-GB datų / skaičių formatą, laikus žymėk UTC. Neversti ir neperrašyti saugomo naudotojų turinio. Dokumentaciją ir galutinę ataskaitą palik lietuvių kalba. Klasės ir metodai anglų kalba. Išlaikyk Bootstrap / Razor bei tamsų violetinį CreatorVault dizainą. UI trumpai žymėk „Simulated payment — no real charges“.

Naujausias 2026-12-08 UX ir EUR / USD / GBP kainodaros papildymas prieš C įgyvendintas ir patikrintas; dabartinė būsena STATUS / AUTONOMOUS_PROGRESS. Aktyvus C blokas pagal naujausią pavedimą.

## Valiutos ir UX po B

- Valiutos turi atskiras administratoriaus kainas: CurrencyCatalog / PricingService, EUR / USD / GBP (precision 2), jokio automatinio FX. Product.Price tik EUR; trūkstama kaina skiriasi nuo 0. Išlaikyk vieną cart / order valiutą, Order.Currency ir istorines pinigų / plano kopijas. API / ataskaitose visada pateik valiutą, skirtingų valiutų nesumuok. C API ir ataskaitos privalo išlaikyti šias valiutų taisykles.
- Admin unread yra asmeninis versijuotas skaitymo žymeklis, ne darbo būsena. GET nežymi matytu; tik individualaus matomo detail CSRF POST. Support skaičiuoja pokalbius, Reviews tik unseen Pending / nepašalintus. Reset audit reason yra privatus; klientui tik DecisionMessage, vienkartinis atominis reset ir produkto outcome pranešimas. Išlaikyk apsaugotą checkout review, idempotency ir tiesioginį Library atsisiuntimą. Detalės D022–D024.
## Saugumas ir duomenys

- Serveris nustato naudotoją, kainas ir teises. Kiekvienam privačiam objektui tikrink savininką; Admin veiksmams tikrink rolę. POST formoms CSRF apsauga; GET nenaudok administravimo pakeitimams.
- Privačių ZIP nedėk į wwwroot; jų pavadinimų ir kelių nepriimk kaip patikimų iš kliento. Slaptažodžių, tikrų asmens duomenų ir paslapčių nedėk į Git ar logus. Naudok User Secrets / aplinkos kintamuosius; neviešink DB turinio ar pilnų prieigos raktų.
- Laikai saugomi UTC, sumoms nenaudok double. Visoms naudotojo valdomoms kolekcijoms filtrai, ribotas puslapiavimas ir serverio validacija. Atsakymuose neatskleisk kitų klientų duomenų.
- Jokio DB trynimo, `git reset --hard`, `git clean -fd` ar senų migracijų perrašymo. Naudok naujas migracijas; esamų duomenų backfill, kai reikia. Prieš migracijų taikymą saugok vietinę DB atsarginę kopiją už Git ribų. Netaisyk nesusijusio kodo.

## Patikra ir užbaigimas

- Pradėk nuo `git status` ir SDK patikros. Užfiksuok naudotojo jau turėtus pakeitimus ir nepriskirk jų sau. Be atskiro nurodymo nepushink ir nemergink. Commit naudotojas daro po savo patikrinimo.
- Po etapo paleisk Web build ir aktualius testus; svarbioms DB / teisių / lygiagretumo taisyklėms SQLite integraciniai testai. Nepranešk apie nepaleistus testus kaip sėkmingus. Build ir Core testai savaime neįrodo Web scenarijaus veikimo.
- Įprastos komandos iš repozitorijos šaknies: `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj` ir `dotnet test .\Tests\LicenseManager.Tests.csproj`. Šakninis `LicenseManager.Practice.csproj` yra atskiras konsolinis prototipas.
- Atnaujink `docs/STATUS.md`, realių endpointų inventorių `docs/actual-endpoints.csv` ir pagrįstus sprendimus `docs/DECISIONS.md`. `docs/planned-endpoints.csv` yra planas, ne įgyvendinimo įrodymas. Kodo apimtį pagrįsk realiu matavimu ir aiškiomis išimtimis.
- Pabaigoje pateik: ką pakeitei, kokiuose failuose, ką išbandei, kaip naudotojui patikrinti naršyklėje ir 3–5 sakinius paprastu lietuvišku paaiškinimu. Aiškiai atskirk atliktas ir siūlomas rankines patikras bei aplinkos ribotumus. Po prompto 0 nurodyk, ką reikia padaryti prieš promptą 1.
