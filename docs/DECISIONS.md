# Projekto sprendimai

2026-12-07. Šis žurnalas aprašo priimtus sprendimus ir patikrintus pagrindus. Būsimo etapo variantas nėra laikomas jau įgyvendintu sprendimu.

## D001. Vietinis kodas ir naudotojo darbas yra atskaitos taškas

Patikrinta šaka `feature/creatorvault-expansion`, HEAD `e6f8f65`, ne tik plane aprašyta istorija. Pradžioje naudotojo neįtraukti plano ir planuojamų endpointų failai palikti nepakeisti. Ankstesnių taikomų AGENTS failų nerasta; sukurtas šakninis `AGENTS.md`. Tai leidžia kitus etapus tęsti neištrinant ar nepriskiriant sau ankstesnio darbo. Commit, push ir merge palikti naudotojui.

## D002. Promptas 0 nekeičia programos funkcijų

Šiame etape atliekama patikra, matavimas ir dokumentacija. Pirkimo paslaugos perkėlimas, `AddScoped<IPurchaseService, PurchaseService>()`, nauji valdikliai, Razor puslapiai ir testų projekto priklausomybės priklauso promptui 1. Taip dokumentavimo etapas neišsiplečia į dalinį pirkimo įgyvendinimą. Nepakeisti esami C#, Razor, paketai ir migracijos.

## D003. Išlaikomas esamas technologijų rinkinys

Visi projektai taiko .NET 10. Web naudoja MVC/Razor, EF Core, SQLite ir Identity; UI jau turi Bootstrap. Naujos priklausomybės šiam etapui nereikalingos. Verslo taisyklės toliau priklausys Core / paslaugoms, valdikliai koordinuos užklausas; generic repository sluoksnis nekuriamas. User Secrets naudojami asmeniniams nustatymams, jų reikšmės į dokumentaciją nekeliamos.

## D004. Kompiliuojamas kodas atskiriamas nuo veikiančio scenarijaus

[BASELINE](BASELINE.md) pateikia tikslų šaltinio eilučių matavimą pagal aprašytą Roslyn metodą, bet nelygina visų 740 eilučių su jau naudojamu funkcionalumu. 279 eilutės yra dar neprijungtame pirkimo paslaugos failų rinkinyje. Testai, migracijos, snapshot ir konsolė pateikiami atskirai. 5000+ yra būsimos veikiančios sistemos tikslas; jo negalima pasiekti įskaičiuojant neveikiantį ar sugeneruotą kodą. Galutinio runtime naudojimo audito ir išsaugotos matavimo priemonės etapas lieka promptas 17; dabartinis matavimas atliktas laikina priemone už repo ribų, naudojant SDK turimus Roslyn rinkinius, be naujų projekto paketų.

## D005. Esami action metodai ir planuojami endpointai turi atskirus inventorius

`planned-endpoints.csv` išsaugotas kaip 92 ketinimų sąrašas. `actual-endpoints.csv` turi 6 savo MVC action metodų įrašus, nustatytus iš kodo, ne runtime metaduomenų eksporto. Metodams be HTTP apribojimo rašoma `ANY`, o ne priskiriamas neegzistuojantis `[HttpGet]`. MVC alias, Identity bibliotekos puslapiai ir statiniai failai nedidina verslo funkcijų skaičiaus. Katalogo sąrašas yra tik dalis planuojamo GET /products elgsenos; jo negalima žymėti visiškai įgyvendintu su filtrais ir puslapiavimu.

## D006. Duomenų bazė saugoma; esamas indeksas nedubliuojamas

SQLite patikrinta tik skaitymo režimu, neatskleidžiant paskyrų ar licencijų reikšmių. Joje yra visos trys esamos migracijos ir unikalūs `Licenses.OrderItemId` bei `LicenseKey` indeksai. Tai paneigia poreikį prompto 1 metu aklai pridėti dar vieną tokį indeksą. `Order.PaymentStatus` dabartiniame EF modelyje nėra concurrency token, todėl unikalus licencijos indeksas vienas neįrodo pay/cancel saugumo. Konkretus SQLite lygiagretumo sprendimas dar nepriimtas: promptas 1 turi jį parinkti ir patikrinti su nepriklausomais DbContext. Senos migracijos neperrašomos; nauja migracija reikalinga tik realiam schemos pakeitimui, esamiems duomenims išsaugant migravimo / backfill kelią.

## D007. Patikros rezultatai aprašomi atskirai

Web build sėkmė ir 41 Core testo sėkmė fiksuojamos kaip atliktos patikros. HTTP paleidimo bandymas agento aplinkoje nepavyko: DPAPI klaidos ir EventLog prieigos klaida, GET `/` negavo atsakymo. Nepradėtas nesusijęs Windows aplinkos ar raktų taisymas, nepaslėptos klaidos išjungiant logavimą ir nepaskelbta naršyklės patikra sėkminga. Prieš promptą 1 naudotojas turi patvirtinti paleidimą savo terminale; jei problema pasikartoja, atskiras remonto etapas turi nustatyti jos priežastį, išsaugant DB ir raktus.
