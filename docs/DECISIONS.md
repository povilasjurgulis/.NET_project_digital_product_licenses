# Projekto sprendimai

## D008. Promptas 1 sujungia esamą pirkimą su MVC

2026-12-07. Vienintelis PurchaseService perkeltas į Services ir užregistruotas scoped DI. Nauji Orders / Licenses valdikliai naudoja tą pačią paslaugą; klientą nustato Identity UserManager, o kainą – serverio DB užklausa. Palikti tradiciniai MVC adresai `/Orders/Checkout?productId=...`, POST `/Orders/Create`, `/Orders/Details/{id}`, POST `/Orders/Pay/{id}`, POST `/Orders/Cancel/{id}`, `/Licenses` ir `/Licenses/Details/{id}`. Užsakymų sąrašas pridedamas tam, kad būtų galima grįžti prie Pending užsakymo; abu privatūs sąrašai filtruojami ir apriboti 20 įrašų puslapyje. Privatiems atsakymams nustatytas NoStore. Krepšelis ir jo checkout idempotency raktas lieka promptui 8; šiame etape pakartojimo saugumas taikomas mokėjimui ir atšaukimui.

## D009. SQLite optimistinis būsenos tikrinimas ir viena išsaugojimo transakcija

`PaymentStatus.IsConcurrencyToken()` prideda pradinę būseną prie EF UPDATE sąlygos. Pirmas Pending → Paid arba Pending → Cancelled įrašymas laimi; antro pasenusio UPDATE paveiktų eilučių skaičius 0, o jo transakcijos pakeitimai atšaukiami. Pay/pay papildomai saugo jau esamas unikalus `Licenses.OrderItemId` indeksas: net jeigu EF pirmiau bando INSERT, dublis nepraeina ir visas nesėkmingas SaveChanges atšaukiamas. Vienas SaveChanges išsaugo būseną ir visas naujas licencijas; atskirų licencijų commit nėra. Po concurrency / unique konflikto tracker išvalomas ir skaitomas išsaugotas savininko rezultatas. SQLite busy / locked po provider timeout grąžina Retry, UI leidžia bandyti dar kartą; neriboto retry ciklo nėra. Paid / Cancelled atgal neperjungiami, todėl atskiro SQLite rowversion ar proceso atminties užrakto nereikia.

Nauja migracija `20261207174337_PaymentStatusConcurrency` užfiksuoja pakeistus EF metaduomenis snapshot ir migracijų istorijoje. SQL schema nesikeičia: Up / Down sąmoningai be SQL operacijų. Esami unikalūs indeksai nedubliuojami, senos migracijos neperrašomos. Prieš vietinį pritaikymą naudota SQLite backup API su kopija `%TEMP%\LicenseManager.Practice-backups\before-purchase-20261207T174713Z.db`; esamų programos lentelių įrašų palyginimas po migracijos patvirtino, kad jie nepakitę.

## D010. Web scenarijus tikrinamas HTTP ir tikra SQLite

Tests referencuoja Web ir naudoja Microsoft.AspNetCore.Mvc.Testing 10.0.14. Public partial Program reikalingas testų hostui. Tik testuose naudojamos laikinos failinės SQLite DB su tikromis migracijomis, du klientai, tikras Identity cookie prisijungimas, antiforgery ir laikinas Data Protection provider. Testų hostas nesikreipia į vietinę DB ar DPAPI raktus ir pašalina logavimo provider; programos logavimo / saugumo konfigūracija nekeičiama. Atskirų DbContext testai iš anksto perskaito Pending abiem veiksmais, taip pat naudoja užtvarą prieš du realiai persidengiančius SaveChanges. Tikrinami abu pay/cancel laimėjimo variantai, pay/pay, cancel/cancel, įterpimo klaidos rollback ir tikras SQLite rašymo užraktas. Visas rinkinys: 57 sėkmingi atvejai (41 ankstesnis, 16 naujų).

Įprastas Kestrel paleidimas agento smėliadėžėje pakartojo D007 aplinkos klaidas. Paleidus tą patį kodą už jos ribų, katalogo / Identity GET grąžino 200, privatūs anoniminiai GET – 302 į prisijungimą. Grafinės naršyklės ir vietinės naudotojo paskyros pirkimo patikra pateikta kaip rankiniai STATUS žingsniai. Toliau pateikiami D001–D007 yra ankstesnio prompto 0 istoriniai sprendimai.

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
