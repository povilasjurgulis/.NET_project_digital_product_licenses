# Projekto būsena

Atnaujinta 2026-12-07 (Europe/Vilnius). Užbaigtas promptas 1: vieno produkto pirkimas per MVC, imituotas apmokėjimas, atšaukimas ir kliento licencijos. Promptas 0 išsaugotas kaip istorinė [BASELINE](BASELINE.md) patikra. Krepšelis ir CreatorVault dizaino etapas nepradėti.

## Atlikta šiame etape

- Pradinis `git status --short` buvo tuščias; naudotojo neįrašytų pakeitimų nebuvo. SDK 10.0.401, .NET / ASP.NET Core runtime 10.0.12. Išlaikyta esama šaka `feature/creatorvault-expansion`; commit, push ir merge neatlikti.
- Vienintelis `PurchaseService.cs` perkeltas iš ViewModels į Services, išlaikant namespace. Program.cs pridėti Services using ir `AddScoped<IPurchaseService, PurchaseService>()` prieš builder.Build().
- Pridėti OrdersController (Index, Checkout, Create, Details, Pay, Cancel), LicensesController (Index, Details), jų Razor puslapiai ir naudojami sąrašų ViewModel. Kataloge yra „Pirkti“, navigacijoje – „Produktai“, „Mano užsakymai“, „Mano licencijos“. Sąrašai filtruojami DB ir rodo iki 20 įrašų puslapyje; įvestis validuojama serveryje.
- Checkout GET tik parodo produkto informaciją. Create POST iš DB kainos sukuria vieno produkto Pending užsakymą. Identity UserManager.GetUserId(User) nustato savininką; formos clientId, price ir paymentStatus neveikia šių reikšmių. Užsakymo kainos kopija nekinta vėliau keičiant produktą.
- Pay / Cancel yra POST su antiforgery ir Post/Redirect/Get. Paid ir Cancelled – galutinės būsenos. Apmokant kiekvienai eilutei vieną kartą išduodama aktyvi licencija su pradiniu 3 atsisiuntimų limitu. Pakartotas mokėjimas nekeičia rakto ir nesukuria dublių. UI rodo „Mokėjimo imitacija – tikri pinigai nenuskaitomi“.
- Privatiems puslapiams reikalingas prisijungimas ir išjungtas atsakymų kaupimas. Svetimas užsakymo / licencijos ID grąžina 404; sąrašai filtruoja savininką. GET nepakeičia užsakymo būsenos.
- Order.PaymentStatus tapo EF concurrency token. Išsaugant tikrinama pradinė būsena; būsenos pakeitimas ir licencijos įrašomi vienu atominiu SaveChangesAsync. Esamas unikalus Licenses.OrderItemId indeksas paliktas. Konfliktas pašalina pasenusius sekamus objektus ir perskaito galutinę būseną. SQLite busy / locked po riboto provider laukimo pateikia Retry, kurį UI paaiškina klientui.
- Pridėta `20261207174337_PaymentStatusConcurrency` migracija ir atnaujintas snapshot. Tai EF metaduomenų migracija: Up / Down neturi SQL schemos pakeitimų, naujų stulpelių, rowversion ar antro unikalaus indekso nereikia. Senos migracijos nepakeistos.
- Prieš migraciją sukurta nuosekli SQLite backup kopija už Git ribų: `%TEMP%\LicenseManager.Practice-backups\before-purchase-20261207T174713Z.db`. Migracija pritaikyta vietinei DB. Visų ankstesnių programos lentelių įrašai palyginti su kopija ir nepakitę; integrity_check ir foreign_key_check sėkmingi. Paskyrų duomenys ir raktai į išvestį nekopijuoti.

## Atliktos patikros

| Patikra | Rezultatas |
|---|---|
| `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj` | Sėkminga; 0 klaidų, 0 įspėjimų |
| `dotnet test .\Tests\LicenseManager.Tests.csproj` | **57 praėjo**, 0 nepraėjo, 0 praleista; įskaitant ankstesnį 41 Core atvejį |
| SQLite paslaugos integracija | DB kaina ir kainos kopija, pirkimas, atšaukimas, pakartojimai, du savininkai, unikalus indeksas, kelios eilutės vienos transakcijos patikrai, filtrai ir ribotas puslapiavimas |
| SQLite konfliktai su atskirais DbContext | Abu kontekstai iš anksto mato Pending: pay/pay, pay/cancel abiem laimėjimo tvarkomis, cancel/cancel; taip pat tikrai persidengiantys pay/pay ir pay/cancel su užtvara prieš SaveChanges |
| SQLite klaidos | Dirbtinė antros licencijos INSERT klaida palieka Pending ir 0 naujų licencijų; tikras rašymo užraktas grąžina Retry, o atlaisvinus tą patį užsakymą galima apmokėti |
| MVC HTTP integracija | WebApplicationFactory + atskira laikina SQLite DB + tikras Identity prisijungimas ir slapukas. Checkout → Create → Pay → Details → Licenses; atšaukimas; pakartotas Pay / Cancel; kito kliento ID; trūkstamas antiforgery; netinkami filtrai ir įvestis; GET nekeičia būsenos |
| Migracijos | `dotnet ef database update --no-build` sėkminga; `dotnet ef migrations has-pending-model-changes --no-build` nerado skirtumų (komandos vykdytos Web aplanke) |
| Kestrel už agento smėliadėžės ribų | /Products, /Identity/Account/Login, /Identity/Account/Register: 200. Anoniminiai /Orders/Checkout?productId=1, /Orders, /Licenses: 302 į Identity prisijungimą. Procesas po patikros sustabdytas |

HTTP integracijos testai nekeičia vietinės projekto DB, naudoja tik testų atmintyje sugeneruotus slaptažodžius, laikinus SQLite failus ir laikiną Data Protection provider. Tik testų hoste pašalinami logavimo provider, kad Windows EventLog prieiga netrukdytų testuoti MVC. Programos saugumo ir logavimo nustatymai nepakeisti. Nauja priklausomybė tik Tests projekte: Microsoft.AspNetCore.Mvc.Testing 10.0.14 ir Web projekto nuoroda.

Agentui apribotoje smėliadėžėje įprastas paleidimas pakartojo ankstesnes DPAPI / EventLog prieigos klaidas, GET /Products nutrūko be HTTP atsakymo. Tas pats kodas paleistas už šio ribojimo ribų startavo be šių klaidų ir grąžino aukščiau nurodytus atsakymus. HTTP profilis perspėjo, kad nenustatytas HTTPS peradresavimo portas; naršyklėje rekomenduojamas https profilis. Automatinės grafinės naršyklės, vizualinio / mobiliojo išdėstymo ir pirkimo su naudotojo vietinėmis paskyromis patikra neatlikta.

## Dabartinė apimtis ir likę etapai

2026-12-07 pakartotinai pamatuota laikinu Roslyn įrankiu už repo ribų, ta pačia komentarų šalinimo metodika kaip BASELINE. Core + Web be migracijų: **1165 fizinės, 904 netuščios kodo eilutės be komentarų**; atmetus ir vien skliaustus / kabliataškius turinčias eilutes – **655**. Atskirai: Tests 854 fizinės / 706 kodo, migracijos ir snapshot 2130 / 1660, konsolinis prototipas 128 / 109. Neįtraukti bin/obj, generated failai, tools, Razor/HTML/CSS/JS. Tai šaltinio matavimas, ne kiekvieno seno Core metodo naudojimo per UI įrodymas ir ne pasiektas 5000+ tikslas; ankstesnis neprijungtas pirkimo rinkinys dabar naudojamas MVC scenarijuje.

[Faktinių endpointų inventoriuje](actual-endpoints.csv) yra 14 savo MVC action įrašų (6 ankstesni ir 8 nauji). Tai nėra visų Identity, statinių failų ar MVC alias maršrutų skaičius. Planuojamas CSV nepakeistas: /Orders/Create šiame etape kuria vieno produkto užsakymą, todėl dar neatitinka būsimo krepšelio POST /orders scenarijaus.

Kitas etapas, tik gavus užduotį: promptas 2, CreatorVault UI. Vėliau lieka auditas, katalogo plėtra, privatūs failai, licencijų planai, tikri atsisiuntimai, krepšelis (promptas 8), kuponai ir likę plane išvardyti moduliai. Dabartinis atsisiuntimų skaitiklis dar nereiškia įgyvendinto ZIP perdavimo. Create užsakymo POST pakartojimas gali sukurti atskirą Pending užsakymą; šiame etape idempotentiški mokėjimo ir atšaukimo veiksmai, o checkout idempotency raktas numatytas krepšelio etape.

## Siūloma rankinė patikra naršyklėje

Šiuos veiksmus dar turi atlikti naudotojas; jie nėra atliktos grafinės naršyklės patikros ataskaita.

1. Projekto šaknyje paleisk `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --launch-profile https`. Dabartinis adresas `https://localhost:7001`; patikrink terminalo išvestį. Jei naršyklė klausia, pasitikėk savo vietiniu ASP.NET Development sertifikatu.
2. Atidaryk /Products, paspausk „Pirkti“. Neprisijungus turi atsidaryti Identity prisijungimas. Prisijunk arba užregistruok savo bandomą paskyrą; po registracijos, jei reikia, grįžk į /Products ir „Pirkti“.
3. Checkout peržiūroje turi būti produkto DB kaina ir pranešimas „Mokėjimo imitacija – tikri pinigai nenuskaitomi“. Vien atidarymas neturi sukurti užsakymo. Spausk „Sukurti užsakymą“: Details turi rodyti „Laukia apmokėjimo“, kainą ir „Neišduota“.
4. Prieš apmokėdamas tą patį Pending užsakymą atidaryk dviejuose skirtukuose. Pirmame spausk „Imituoti apmokėjimą“, antrame pakartok. Abu turi rodyti tą pačią galutinę būseną ir tą patį licencijos raktą. „Mano licencijos“ turi rodyti vieną šio pirkimo licenciją, jos detalės – tą patį raktą ir 0 / 3 skaitiklį.
5. Sukurk kitą užsakymą ir spausk „Atšaukti užsakymą“. Jis turi likti atšauktas, nauja licencija neišduodama. Jei dar vieną Pending užsakymą atidarysi dviejuose skirtukuose ir viename apmokėsi, kitame atšauksi, laimės pirmas išsaugotas galutinis veiksmas: apmokėtas turi vieną licenciją, atšauktas – nė vienos.
6. Nukopijuok savo /Orders/Details/{id} ir /Licenses/Details/{id} adresus. Atskiroje privačioje naršyklės sesijoje prisijunk antru klientu: šie adresai turi grąžinti 404, sąrašuose pirmo kliento įrašų nėra. Su pirmu klientu patikrink užsakymų būsenų filtrą ir licencijų produkto / aktyvumo filtrus.
7. Peržiūrėk diff ir tik po savo patikros atlik commit. Papildomai tikrintini mobilus išdėstymas, klaviatūra ir realios vietinės sesijos; šio etapo automatika patvirtina HTTP elgseną.

## Paprastas paaiškinimas

Prisijungęs klientas dabar gali pasirinkti vieną produktą, sukurti užsakymą ir imituoti jo apmokėjimą arba jį atšaukti. Kainą ir paskyros tapatybę nustato serveris, o kitų klientų užsakymai ir licencijos neprieinami. Pakartotas ar vienalaikis apmokėjimas nesukuria antros licencijos tai pačiai eilutei ir nekeičia jau išduoto rakto. Apmokėjimo būsena ir licencijos išsaugomos kartu, todėl klaidos atveju nelieka dalinai apmokėto užsakymo. Tikri pinigai nenuskaitomi, o krepšelis ir failų atsisiuntimas bus atskiruose etapuose.
