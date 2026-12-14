# Projekto sprendimai

## D017. Angliškas UI ir tiesioginis My Library atsisiuntimas prieš B bloką

2026-12-07. Naudotojas pakeitė UI kalbą į anglų; AGENTS ir planuose įrašyta pirmenybė, en-GB formatas ir UTC žymos. Saugomi pavadinimai / aprašymai / release notes / istorinės audito reikšmės neverčiami. Paslaugų vartotojui rodomos žinutės ir pagrindinės Identity formos angliškos, likę paskyros nustatymai remiasi jau angliška RCL biblioteka, be naujo scaffolding. B blokas nepradėtas.

Naudotojas patvirtino, kad ankstesnį download mygtuko nebuvimą lėmė Draft, todėl publikavimo eiga netaisyta kaip backend klaida. Admin statusas ir Publish veiksmas dabar aiškesni. LibraryService savininko filtruotoms esamoms licencijoms pateikia bendrą prieinamumą ir naujausią Published pagal esamą Id DESC tvarką. DownloadEligibility iškelta iš esamo DownloadService, kad statuso / expiry / limito taisyklės būtų bendros backend ir abiem klientų puslapiams; Razor tik atvaizduoja rezultatą. Read užklausos nekurtų bilieto ir nekeistų kvotos.

Išsaugotas tas pats CSRF saugomas POST /licenses/{id}/download-tickets. releaseId neprivalomas: praleidus serveris transakcijoje renkasi naujausią Published to paties produkto versiją, pateikus ID lieka konkretus pasirinkimas iš View versions. fromLibrary yra tik fiksuoto nukreipimo pasirinkimas, ne teisių / failų / kainos įvestis. Bilieto savininkas ir failo kelias nustatomi serverio; atominis consume SQL, kvota, expiry ir savininko kontrolė nepakeisti. Admin nesuteiktas kliento savininko tikrinimo apėjimas.

UI turi Store / My Library / Orders ir paspaudimu / klaviatūra valdomą Account meniu. Admin sekcijos grupuojamos, aktyvi paryškinama; techniniai laukai išskleidžiami. Bibliotekos kortelėje trumpa priežastis, likutis ir Download ZIP; ilgasis perdavimo pradžių paaiškinimas perkeltas į details. Vieno puslapio paginacija paslėpta.

Tikra naršyklė atskleidė netyčinį implicit Required tuščiam neprivalomam Changelog. ReleaseForm.Changelog ir neprivalomi produkto Description / RequiredPlugins tapo nullable, išlaikant StringLength ir esamą paslaugų tuščių reikšmių apdorojimą. Tai įvesties modeliai, ne EF schema. Pridėtos regresijos tuščioms formos reikšmėms, angliškai kainai ir 7 bibliotekos scenarijams; visas rinkinys 88/88. SQLite migracijų modelio patikra false, naujų migracijų nėra.

Įprastą build užrakino jau naudotojo veikiantis Web procesas; jis nebuvo stabdomas. Build / testai sėkmingai vykdyti izoliuotame artifacts kataloge (0 build klaidų / įspėjimų), atskiras Native Kestrel / Edge scenarijus patvirtino desktop / mobile, account settings, draft, tiesioginį naujausią ZIP su SHA-256, limitą / reset, savininką ir Tab → Enter atsisiuntimą. Vietinė DB ir esami ZIP patikroms nenaudoti. Tęstinumas ir komandos STATUS / AUTONOMOUS_PROGRESS.

## D011. A blokas yra viena autorizuota užduotis su šešiais nuosekliais etapais

2026-12-07. Naudotojas aiškiai sujungė seno plano promptus 2–7, todėl AGENTS aktyvaus etapo taisyklė papildyta šia apimtimi, išsaugant kitas taisykles. Po kiekvieno etapo vykdyti build ir aktualūs testai, keisti STATUS, actual-endpoints ir AUTONOMOUS_PROGRESS. Pradinis naudotojo docs/CODEX_3_UZDUOTYS.md nepakeistas. Krepšelio ir kitų blokų nedaryta; commit / push / merge / publikavimas palikti naudotojui.

## D012. UI ir auditas remiasi realiais scenarijais

Bootstrap ir Razor išlaikyti; tamsus bendras Layout ir Admin sidebar rodo tik įgyvendintus modulius. Login / Register / Logout puslapiai parašyti siaurai, naudojant UserManager / SignInManager ir antiforgery, be blanket Identity scaffolding. Saugi vietinio returnUrl patikra ir tikra registracija / cookie / logout patikrinti. Kiti Identity bibliotekos puslapiai neperkurti.

AuditService tik įtraukia įrašą į kontekstą. Paslaugos transakcija apima ir verslo pakeitimus, ir auditą; CLI AdminSetup naudoja tą patį scoped kontekstą ir išorinę transakciją aplink Identity SaveChanges. CLI autorius aiškiai System:AdminSetup, MVC autorius iš NameIdentifier claim. Santraukos formuojamos iš pasirinktų metaduomenų; slaptažodžiai, pilni licencijų raktai ir bilietai nefiksuojami. UI auditas tik skaitomas.

## D013. Katalogo archyvavimas ir planų kopijos išsaugo istoriją

Produktų kūrimas / redagavimas perkeltas į Admin, senas Create pašalintas. Kategorijos / produkto / numatyto plano archyvavimas paslepia naują pirkimą; esamos licencijos ir paskelbtos nearchyvuotos versijos išlieka pasiekiamos pagal licencijos teises. Viršeliai parenkami tik iš dviejų vietinių SVG, ne iš kliento savavališko URL. Rikiavimo whitelist newest/oldest/name, pageSize iki 100, visos užklausos filtruojamos prieš materializavimą. Kainos išlaiko dabartinį decimal formatą, pinigų modelio migracija lieka krepšelio etapui.

License gauna plano pavadinimo, limito ir konkrečios UTC galiojimo pabaigos kopiją išdavimo metu; planų keitimas jos nepakeičia. Galiojimą tikrina TimeProvider. Pradiniai konstruktoriai / Core testai palikti. License.Revision yra paprastas SQLite tinkamas concurrency token, atnaujinamas keičiant teises ar kvotą; tai nėra rowversion. Limit=0 reiškia nulį, expiry=null – be pabaigos. Mažinant limitą skaitiklis nemažinamas, reset išlaiko raktą / aktyvumą / istoriją. Bulk all-or-nothing iki 100 skirtingų licencijų, kiekvienas pakeitimas audituojamas. AdminGrant kuria atskirą Paid, 0 EUR Order + OrderItem + License ir auditą vienoje transakcijoje.

## D014. ZIP laikomas privačiai; filesystem nėra DB transakcijos dalis

IFileStorage / LocalFileStorage registruotos DI. Numatyta saugykla LocalApplicationData/CreatorVault/PrivateStorage, serverio nustatymas privalo būti už Web turinio katalogo. GUID storage key validuojamas, originalus vardas naudojamas tik saugiam rodymui / Content-Disposition. Failas tikrinamas srautu: plėtinys, ZIP signatūra, dydis, SHA-256, be išpakavimo / vykdymo. Kestrel ir formos riba suderinta, o srautinis failo limitas tikrinamas nepriklausomai nuo kliento Length.

Laikinas failas pervadinamas tame pačiame diske; DB klaidos atveju naujas failas kompensuojamas, po proceso nutrūkimo gali likti našlaitis. Tai sąmoningai nevadinama bendra ACID. Publish tikrina egzistavimą, dydį ir SHA-256; paskelbto failo negalima pakeisti, naujam ZIP nauja versija. Viešos projekcijos neturi StorageKey ar disko kelio. ZIP antivirusas nepridėtas ir signatūra tokiu skenavimu nevadinama.

## D015. Bilietas ir kvota yra atominis savininko sprendimas SQLite

Bilietas yra 32 kriptografiškai atsitiktiniai baitai, base64url, 60 sekundžių, susietas su klientu / licencija / versija. DB saugo tik SHA-256 hash. Issuance kvotos nenaudoja; kiekviename consume iš naujo tikrinama nuosavybė, Paid / leistina kilmė, aktyvumas, expiry, limitas ir paskelbta nearchyvuota to paties produkto versija. Tikras failo srautas atidaromas ir dydis tikrinamas prieš nurašymą.

Rašymo transakcijoje sąlyginis SQL padidina DownloadCount tik kai Count<Limit, leidžiama licencija ir savininkas; kitas sąlyginis SQL sunaudoja tik galiojantį nepanaudotą bilietą. Abu paveiktų eilučių skaičiai privalo būti 1, o TransferStarted istorija įrašoma toje pačioje transakcijoje. Priešingu atveju rollback. Dviejų DbContext paskutinės kvotos ir to paties bilieto lenktynės, replay bei istorijos INSERT klaida patikrintos. SQLite laukimas 5 s, iki trijų bandymų; nuolatinis užraktas gali neleisti įrašyti net Busy įrašo, tada saugus įspėjimas.

GET perduoda atidarytą srautą, range išjungtas, HEAD grąžina 405 be nurašymo, atsakymai no-store / no-referrer. Pilnas bilietas verslo loguose nefiksuojamas. Diegiant su išoriniais prieigos logais URL paslaptį reikia redaguoti / nefiksuoti. DownloadAttempt saugo prašančio kliento ID ir tik patikrintus licencijos / versijos ID; svetimiems / nežinomiems ID jie null. IP gaunamas iš ryšio, ne iš X-Forwarded-For. Rezultatas yra perdavimo pradžia, ne patvirtintas pilnas gavimas; atstatymas tik audituotas Admin veiksmas, savitarnos pagalba bus vėlesniame bloke.

## D016. Galutinis A rezultatas patvirtintas trimis patikros lygiais

81/81 .NET testai, tikri SQLite / Identity / antiforgery HTTP scenarijai ir atskira headless Edge patikra su laikinomis paskyromis / DB / saugykla. Tik Testing hoste UseStaticWebAssets užtikrina tikrus CSS / JS; pirmas bandymas be jų nelaikytas vizualine sėkme. Patikrintas desktop / mobilus vaizdas, klaviatūros fokusas; rastas mobiliojo audito SHA teksto perpildymas pataisytas ir pakartotinai patikrintas. Įprasta programa su vietine migruota DB taip pat tikrinta GET užklausomis.

Prieš visas penkias migracijas patikrinta nuosekli SQLite backup kopija %TEMP%/LicenseManager.Practice-backups/before-block-a-20261207T195357Z.db. Smėliadėžės EventLog klaidą įveikus oficialiu leidimo mechanizmu, migracijos užbaigtos; įspėjimai apie SQLite lentelių perstatymo PRAGMA neišjungti. Ankstesni duomenys pagal visus senus laukus sutapo su kopija, integrity / FK patikros sėkmingos, model pending changes nėra. Nauji fake naudotojai ar testiniai pirkimai vietinėje DB nekurti.

Endpointų inventorius eksportuojamas iš runtime MVC action descriptors per pasirenkamą EXPORT_ENDPOINTS=1 testų komandą, ne viešą endpointą. Jame 52 įrašai, įskaitant Home ANY ir HEAD apsaugą; Identity / static / aliases neįtraukti. 92 planuojami endpointai nevadinami užbaigtais. Roslyn matavimas: Core+Web be migracijų 2137 kodo eilutės, 1624 be skliaustų eilučių; testai, migracijos ir konsolė atskirai. 5000+ tikslas nepasiektas ir kiekiui kodas nedaugintas. Toliau – istoriniai ankstesnių etapų sprendimai.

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

## D018. B bloko nuoseklūs etapai, EUR centai ir užsakymo kopijos

2026-12-08. Naudotojas patvirtino UI ir pavedė visą B (8–13), C nepradėti. Pradinis Git medis švarus, 8e1b64b. Naujas DB krepšelis neturi quantity; unikalus klientas / produktas ir iki 100 įrašų. Išlikęs Buy now naudoja tą pačią PricingService kaip krepšelis. Decimal viešasis Product.Price / OrderItem.PriceAtTheTime kontraktas išlaikytas, vienintelė DB reikšmė dabar INTEGER centais per EF konverterį (AwayFromZero). Senos TEXT kainos migruojamos; generuoti seed UpdateData pašalinti, kad nepakeistų naudotojo kainų. SQL peržiūrėtas ir migracijos iš senos DB testas išsaugo 12.34 / 7.89. Senų pavadinimų kopijų atkurti neįmanoma: backfill naudoja migracijos metu esamą pavadinimą, išduotos licencijos taisykles ir plano galiojimą; ateities užsakymai viską kopijuoja checkout metu.

Kliento / checkout GUID rakto unikalumas užtikrintas DB ir SQLite immediate transakcija; kartojimas grąžina tą patį order. Mokėjimas šalina tik order užfiksuotų CartItem ID įrašus. Naujos įdėtos prekės ir vėlesni apmokėjimo pakartojimai jų netrina.

## D019. Kupono pasiūlymas, mokėjimo transakcija ir aktyvi paskyra

Pending turi nuolaidos / taisyklių kopiją; naudojimas registruojamas tik mokėjime. Mokėjimo metu tikrinamos dabartinės datos / aktyvumas / ribos ir kopijos sutapimas, naudojant priimtas eilučių kainas. Pasikeitęs pasiūlymas lieka Pending, UI prašo atšaukti ir peržiūrėti checkout, sumos tyliai nekeičia. Sumažinimas neviršija tinkamų produktų sumos, procentinė nuolaida apvalinama iki cento. Globalus ir kliento limitas, redemption, order, licencijos bei krepšelis toje pačioje SQLite rašymo transakcijoje. Ankstesnė SaveChanges užtvara testuose pakeista vienalaikio starto užtvara: SQLite dabar serializuoja iki skaitymo, o nepriklausomų kontekstų pay/pay ir pay/cancel regresijos išlaikytos.

Identity LockoutEnd ir UserManager / RoleManager naudojami paskyroms valdyti. Cookie principal tikrinamas kiekvienoje užklausoje, rolės atnaujinamos; blokavimas tikrinamas ir atsisiuntimo / mokėjimo paslaugose. Jokio naujo slaptažodžių mechanizmo. SQLite transakcija apsaugo nuo dviejų lygiagrečių paskutinio aktyvaus Admin pašalinimų; sau neleisti užblokuoti / pašalinti Admin. API raktų dar nėra (C apimtis); jiems būtina naudoti tą pačią AccountAccess.

## D020. Vienkartinis pagalbos reset ir transakciniai pranešimai

Support tekstai tik paprastas koduojamas tekstas, be priedų. Sąrašai / žinutės ribojami ir puslapiuojami. Unikalus filtruotas LicenseId indeksas leidžia tik vieną laukiantį DownloadReset; uždarius kliento prašymą jis atmetamas. Uždaryti pokalbiai neatidaromi iš naujo. Atstatymas reikalauja aktyvios nepasibaigusios licencijos su pasiektu teigiamu limitu; sprendimas nesuteikia aktyvumo ar naujo galiojimo. Admin approve naudoja bendrą LicenseAdminService metodą, kuris reikalauja išorinės transakcijos ir pats neišsaugo. Pending → sprendimas, reset, auditai atominiu būdu; jau nuspręsto prašymo kartojimas nieko nekeičia.

NotificationService.QueueAsync tik prideda DbContext įrašą. SaveChanges / commit priklauso verslo veiksmui. Unikalus recipient / event raktas ir savininko read užklausos saugo nuo dublių ir svetimo skaitymo. Release pranešimas visiems skirtingiems savininkams įrašomas SQL vienoje publikavimo transakcijoje; nėra visos auditorijos materializavimo. Mokėjimas, licencijos pakeitimai, Admin atsakymas ir reset sprendimas generuoja tikrus DB pranešimus. Nuorodos tik vietinės, jų tiksliniai endpointai toliau tikrina savininką.
## D021. Pirkėjų atsiliepimai ir B užbaigimo įrodymai

2026-12-08. Atsiliepimą leidžia tik apmokėtas Purchase OrderItem; AdminGrant nepakanka. Filtruotas unikalus indeksas klientui / produktui, soft delete, Pending po redagavimo, tik patvirtinti nepašalinti viešame kiekyje / vidurkyje. Moderatorius keičia būseną su priežastimi bei auditu, ne kliento tekstą. Tekstas Razor koduojamas; autoriaus asmeniniai duomenys viešai nerodomi.

B patikrintas 114 SQLite / HTTP testų, native Edge pilnu kelių produktų / kupono / ZIP / reset / notifications / review scenarijumi ir mobiliu klaviatūros valdymu. Runtime inventorius 92 turi Home ir HEAD, todėl sutapimas su 92 punktų planu nereiškia viso plano užbaigimo. C nepradėtas. Penkios naujos migracijos pritaikytos po verified backup; senų 17 lentelių duomenų kontrolinės sumos sutapo, pinigai palyginti centais. Pilnos komandos / laikinos kopijos adresas / ribos STATUS.
## D022. Kelių valiutų saugojimas ir patvirtintas checkout pasiūlymas

2026-12-08. EUR išlaikomas vieninteliame esamame Products.Price INTEGER stulpelyje (decimal konverteris); HasEurPrice atskiria trūkstamą kainą nuo 0. Kitų valiutų ProductPrice turi vieną (ProductId,Currency) raktą ir INTEGER AmountMinor; EUR eilutę tame rinkinyje draudžia DB check, todėl dviejų išsiskiriančių EUR šaltinių nėra. CurrencyCatalog vienas sprendžia palaikymą / tikrą konkrečios valiutos kainą. USD / GBP automatiškai nekopijuojami. Currencies:Supported konfigūracija plečiama kitais dviejų minor-unit skaitmenų kodais; dabartinė tiksli precision=2 visoms palaikomoms valiutoms, kitos precision dar nepalaikomos. Ankstesnį FX draudimą pakeičia D037; senos rankinės kainos išsaugomos.

Prisijungus DB CartState.Currency yra autoritetinga, anoniminiam storefront pasirinkimui HttpOnly SameSite cookie. Currency POST su CSRF visą krepšelį perskaičiuoja ta pačia PricingService; trūkstama bet kurio produkto kaina ar netinkamas kuponas neleidžia pakeisti valiutos. Išsiėmus paskutinę prekę / Clear pašalinamas pritaikytas kuponas. EUR istorijai ir esamiems fiksuotiems kuponams migracijos default EUR; nauja Order.Currency ir pinigų / taisyklių kopijos nekinta keičiant kainas ar pasirinkimą.

Fiksuotam kuponui aiški Currency; procentiniam be minimumo visos palaikomos valiutos. MinimumTotal > 0 galioja tik MinimumCurrency; kitoje valiutoje atmetama, jokio FX. Fiksuoto kupono minimumas privalo naudoti jo valiutą. EUR senų Pending kuponų snapshot formatas išsaugotas, kitoms valiutoms kopija apima valiutą. Naudojimas vis dar mokėjimo transakcijoje, be antro redemption.

GET checkout sukuria DataProtection apsaugotą 30 min. review token, susietą su kliento ID / konkrečiu produktu arba cart / valiuta ir kainų, plano, prekių bei kupono fingerprint. POST token tikrina serveryje; CreateCheckoutAsync tame pačiame SQLite rašymo sandoryje vėl skaičiuoja autoritetingą pasiūlymą. Pasikeitimas grąžina naują sumą ir naują token be order; reikia pakartotinai patvirtinti. GUID idempotency išliko, pakartojimas grąžina jau sukurtą order. Mygtukai Create unpaid order → Complete simulated payment tiksliai nusako būsenas. C būsimi API / ataskaitos privalo naudoti šią kainodarą ir Currency, grupuoti sumas pagal valiutą; skirtingų valiutų nesumuoti.

## D023. Ką skaičiuoja Admin ženkliukai

AdminSeenItem raktas (AdminId,Kind,EntityId), Version ir SeenAtUtc. Support badge: skirtingų pokalbių, kurių CustomerActivityVersion (paskutinės kliento žinutės ID) didesnė už šio Admin seen versiją, kiekis. Pradinis prašymas įtraukiamas, DownloadReset yra toks pats pokalbis; kelios žinutės duoda vieną badge vienetą. Admin atsakymai / sprendimai naujos customer activity nesukuria. Pokalbio statusas nekeičia skaitymo būsenos, todėl ir uždarytas neperžiūrėtas pokalbis gali likti unread.

Reviews badge: tik Pending, nepašalinti atsiliepimai, kurių kliento create / edit versija dar neperžiūrėta šio Admin. Approve / reject / delete visada išima iš badge, bet peržiūrėtas Pending toliau lieka moderavimo darbo eilėje. Vienas Admin nepakeičia kito būsenos.

GET sąrašas ir detail DB nekeičia. Tik matomo individualaus detail JS (visibility + intersection) atlieka CSRF POST su tiksliai renderinta versija. Be JS yra Mark this item as viewed forma. Negalima siųsti būsimos versijos; MAX upsert neleidžia senam POST sumažinti seen. Nauja veikla po renderinimo / ack lieka unread, net jei senas POST vėluoja. Sąrašų unread ID užkraunami ribotai vienu query, ne Razor cikle. 0 slepiama, >99 rodoma 99+. Skaičiai atnaujinami naviguojant, po ack, grįžus į langą / tab per read-only GET, be WebSockets ar periodinio polling.

## D024. Reset sprendimo ir audito atskyrimas; formų UX

Reset pradžia tik iš savo licencijos / išnaudotos būsenos, klientas mato produktą / planą / license label, rašo priežastį, ne ID. Pending dublius valdo tas pats unikalus indeksas / transakcija; UI nukreipia į esamą prašymą ir Library rodo View reset request. Santrauka virš pokalbio atskiria Pending / Approved / Declined sprendimą nuo Conversation status. Approved veda į My Library, kur tebėra bendra download eligibility.

SupportTicket.DecisionReason tebėra vidinis auditas; DecisionMessage — atskiras klientui skirtas tekstas. Decline reikalauja viešo paaiškinimo. Istorinės vidinės priežastys nekopijuotos klientui: null DecisionMessage rodo saugų bendrą tekstą. Admin mato klientą, produktą, dabartinį usage, pradinę priežastį ir atskirus approve / decline veiksmus. Bendras LicenseAdmin reset toliau toje pačioje transakcijoje; jau nuspręsto request replay neatstato vėlesnių panaudojimų. Vienas sprendimo notification su produkto vardu ir outcome; bendras papildomas reset notification šiam atvejui nebekuriamas, dedup / ownership ir transakcinis save išlaikyti.

Kupono scope All / Product / Category serveryje tikrina nuorodas, named selectors ir ribota paieška pakeičia ID įvedimą. Produkto kainos / kategorija / planas, grant ir licencijų / istorijos filtrai taip pat rodo pavadinimus. No expiry / Unlimited aiškūs pasirinkimai; vietinis schedule turi pasirinktą UTC / Europe/Vilnius / Europe/London / America/New_York zoną. DateTime.SpecifyKind nėra vietinio laiko konversija: naudojama TimeZoneInfo, atmetami DST praleisti / dviprasmiai laikai, end > start. Įvestys išlaikomos klaidos atveju, laukų validacija / trumpas preview ir Save / Cancel. Legacy system labels (Uncategorized / Standard / Presets) mapinami rodymui, vardų / aprašų duomenys neperrašomi.

## D025. C integracijų raktai ir API riba

2026-12-08. API-key autentifikavimas yra atskira `ApiKey` schema; `orders:read`, `licenses:read`, `licenses:validate` policies reikalauja būtent jos ir scope claim. Identity cookie nėra pakaitalas. 32 kriptografiškai atsitiktiniai baitai, cvk_ formatas, 12 simbolių safe prefix, SHA-256 visos paslapties hash DB. Pilnas secret tik kūrimo HTTP atsakyme su no-store, ne TempData / loguose / URL. Settings tik owner ir CSRF. Key turi pavadinimą, UTC create / expiry / last-used / revoke; aktyvaus savininko būsena tikrinama kiekviename request. Limitai 1–365 dienos, iki 20 galiojančių neatšauktų raktų vienam savininkui.

API grąžina tik savo orders / licenses, nerodo pilnų license keys. Validate JSON body, svetimam ir neegzistuojančiam vienodas `{valid:false}`. Naudoja bendrą DownloadEligibility, kvotos nekeičia. Tai būsenos / likusios kvotos serverio patikra, ne offline DRM ar ZIP bilietas. Catalog naudoja CatalogService / CurrencyCatalog, trūkstama valiutos kaina null, o 0 — free; pinigai amountMinor / currency / precision=2, UTC timestamps su aiškiu Z. Page 1–10000, pageSize 1–50, q iki 100. API 401 / 403 / 404 / 429 ProblemDetails; fiksuotas 60/min langas dalijamas visiems to savininko raktams, public catalog — pagal remote address. Procesinė atmintis, ne distributed; reverse-proxy forwarded-address politika automatiškai neįjungiama. API POST Validate sąmoningai be cookie CSRF, nes veikia tik su Authorization header; MVC POST apsaugos išliko, tai tikrina runtime inventory testas.

## D026. Ataskaitų semantika ir CSV

Vienas ReportService duoda HTML / CSV duomenis, DB parametrizuotos SQLite agregacijos sumuoja esamus INTEGER minor units, ne REAL / double. Paid Purchase pardavimai grupuojami pagal istorinę Order.Currency; AdminGrant ne sales. UTC [From,To), datos be laiko, daugiausia 366 dienos. Order / license cohort pagal order creation, download / support pagal jų event creation. Status filtras yra susijusio order status, produktas order pajamoms reiškia visą užsakymą, kuriame yra produktas; popular lentelėje tik to produkto eilutės prieš order discount. UI tai paaiškina expandable help. Active / expired skiriasi nuo suspended: inactive skaičiuojama tik suspended, expired tik active su praėjusiu expiry. Licencijos apima ir AdminGrant. Atviri support Open arba WaitingForCustomer. Transfer starts nėra patvirtinti baigti ZIP.

CSV UTF-8 BOM, nekintamos antraštės, invariant skaitmenys / minor units / precision, quote / newline escaping, user string formula prefix apsauga. Iki 100 populiarių produkto / istorinio pavadinimo / valiutos grupių ir ribotas laikotarpis; nėra pilno klientų / order eilučių dump, IP / secrets / keys. Admin rolė tikrinama HTML ir export. Grafikas nepridėtas, nes esamos realių agregacijų lentelės aiškesnės šiai apimčiai.

## D027. Rinkinių kainos, persidengimas ir užsakymo kopijos

Roslyn C matavimas po pagrindinių funkcijų buvo trumpesnis nei 5001, todėl pagal C pavedimą pridėtas visas rinkinių scenarijus, ne LOC padding. ProductBundle turi 2–20 skirtingų esamų viešai prieinamų produktų, savo atskiras BundlePrice sumas palaikomoms valiutoms, revision token, audituotą create/edit/archive. Missing price skiriasi nuo 0. BundleCartItem atskiras nuo įprasto CartItem, unique owner/bundle. Badge skaičiuoja vieną pasirinktą rinkinį kaip vieną item; krepšelyje iki 100 išskleistų produktų.

Aiški overlap taisyklė: vienas ProductId per checkout, nepriklausomai nuo rinkinių / individualaus įrašo. Add tikrinamas SQLite sandoryje, dar kartą PricingService po galimų Admin pakeitimų; konfliktą klientas turi pašalinti, negauna tylaus dvigubo pardavimo. Rinkinio centai dalijami lygiomis dalimis, remainder pagal ProductId didėjimą; 1001 → 501 + 500. Kuponai taikomi toms komponentų sumoms su esamomis produkto / kategorijos / valiutos taisyklėmis.

PriceQuote fingerprint įtraukia rinkinio ID / vardą / kainą / cart ID ir komponentų planus. OrderItem saugo rinkinio vardo, kainos minor units ir ID kopijas kartu su komponento kaina / pavadinimu / plano taisyklėmis; rinkinio total kiekvienoje kopijoje yra metadata, jo negalima sumuoti per komponentus. Order total toliau suma PriceAtTheTime minus discount. Viena licencija kiekvienam komponentui, tas pats atominis mokėjimas / kuponas / notifications / cart cleanup. Mokėjimas šalina tik snapshottintus originalius abiejų tipų cart ID; replay neliečia naujų įrašų. Vėlesnis bundle edit / archive senų order kopijų nekeičia. Įprastas produkto planas lieka vienintelis licencijos taisyklių šaltinis.

## D028. Demo ir sąžiningas matavimas

`--seed-demo` tik Development, aiški CLI, ne startup hook. Migracijos taikomos atskirai, seed atsisako jei schema pending. Database:Path leidžia izoliuotą demo. UserManager / RoleManager, slaptažodis tik Demo:Password env / User Secrets. Vienas SQLite sandoris ir DemoSeedRun marker; vardų kolizijos be markerio — klaida, ne realių paskyrų pasisavinimas. Sugeneruoti private sample ZIP valomi jei sandoris žlunga; į Git nepatenka. Demo specialiai paskelbtos versijos nėra įprasto upload automatinis publikavimas.

SDK Roslyn tools/Measure šalina tik tikras syntax comments, string // lieka kodu. Atskirai physical / nonempty / code / brace-only / DTO/form / template / žinomas legacy compatibility. Pastarasis išlaikomas suderinamumui, bet GetCheckoutAsync / CreateOrderAsync ir tik seno console/tests naudojamas License ID constructor neįskaičiuojami kaip aktyvus UI funkcionalumas. Identity adapteriai konservatyviai išimami. Matavimas nerodo, kad visos property yra verslo logika; Domain / HTTP / composition / persistence / UI modelių kategorijos atskiros. Endpoint metadata iš testinės programos, schema/policy/CSRF ir 92 planuotų funkcijų palyginimas su išsaugotų MVC route atitikmenų sąrašu. 118 runtime entries nėra 118 plano funkcijų ar šimtai MVC alternatyvų. Tikras 5001 tikslo trūkumas paliekamas ataskaitoje, kodas neilgintas skliaustais.

## D029. Mažas valiutos valdiklis ir migracijų procedūra

Store / product / bundle / Cart / Checkout turi vieną mažą currency select. JS change automatiškai pateikia tą pačią CSRF POST formą; no-JS Apply currency yra tik noscript. Home / Privacy / Account / Admin / istoriniuose order puslapiuose valdiklio nėra. Serverio atmestas switch grąžina tikrą išlikusią cart valiutą ir konkrečią priežastį, ne USD etiketę ant EUR skaičiaus. USD kainas vis tiek įveda Admin — automatinio Ankstesnį FX draudimą pakeičia D037; senos rankinės kainos išsaugomos.

C migracijų vykdyme backup nepavykimo po kurio klaidingai paleista EF komanda incidentas užfiksuotas STATUS / FINAL_REPORT; tai ne leidžiama taisyklės išimtis. Atkūrimas neimituojamas: tik po-migravimo verified kopija ir integrity/FK patikra. Ateityje backup ir migracija — atskiros komandos, nesėkmė turi sustabdyti vykdymą. tools/backup-database.py pats niekada nekviečia EF. Senos migracijos / duomenys / ZIP neperrašomi.


## D030. Moderavimo matytos versijos kontraktas

2026-12-14. Revision hidden abiejuose individualaus Admin detail sprendimuose. Serveris tikrina prieš status idempotency / audit. Pasikeitusi versija turi būti iš naujo peržiūrėta; DB token lieka paskutinė apsauga. Seen CustomerActivityVersion nėra moderation Revision pakaitalas. Native ir atskirų HTTP scopes A→B approve/reject regresija.

## D031. Renewal yra atskiras užsakymo tipas, ne antras produkto pirkimas

OrderOrigin pridedamas Renewal=2 nepakeičiant 0/1; snapshot RenewalPurchase 1:1 Order, nėra naujo OrderItem / License. Priimto offer kaina/ISO/nauda užrakinama order creation su signed owner/expiry/fingerprint review; po jo editable offer neperrašo snapshot. SQLite write tx prieš read ir License Revision saugo du teisėtus renewals / quota dalyvius. Payment, history PK OrderId, license, audit / notify kartu; replay nieko neprideda. Cancel / failure be naudos. Suspended / unavailable account atmetami; expired tik kai atkuriama ir data, ir kvota; perpetual reikalauja allowance ir netampa finite. Limit didinamas ne reset, Count/Key nekinta. Coupons netaikomi. Reports / CSV Purchase ir Renewal pagal ISO atskirai, grants ne revenue; API atskiria Origin ir renewal snapshots, verified buyer tebėra tik originalus Paid Purchase.

Plan ID snapshot naujoms eilutėms iš originalaus plano, senoms backfill tik istorinio vardo sutapimu. Unmatched null nespėjamas iš vėliau pakeisto produkto. Klientui tiksli support priežastis. Aktyvus renewal offer gali galioti originaliam archyvuotam planui — plan archive draudžia naujų produkto pirkimų planą, bet savaime neatima istorinių licencijų. Offers active/archive valdoma atskirai.

## D032. CSV server preview ir bendras grant sandoris

1 MB UTF-8 / 100 data rows, TextFieldParser CSV quotes / newlines. customer_email,product_id,download_limit,validity_days; blank=plan, limit 0..1m, days 0 = perpetual arba 1..3650. Invalid rows rodomos, nieko negrantuoja. DB typed preview tik konkrečiam Admin,30 min. signed token, no raw file. Confirm pakeistos customer/product/plan kopijos ar unavailable būsenos nepriima; visa validacija prieš grant, existing ownership explicit allow. GrantWithinTransactionAsync vienas bendras manual/CSV grant taisyklių šaltinis, caller owns tx. Batch idempotency nepriklauso nuo browser mygtuko; receiptLicense IDs ir audits atominiame sandoryje. Naujas upload yra naujas preview, o ne buvusio batch replay.

## D033. Expiry reminders, būsenos ir worker

TimeProvider scoped processing, 7 dienos / 1 diena / expired nesikertantys langai; late run tik dabartinis langas. Persist LicenseId/ExpiryVersion/Kind receipt, notification deduplikacija; SQLite serializuoja nepriklausomus vykdytojus. Superseded = senesnė expiry versija arba senesnis to paties expiry laiko langas; senas pranešimas read+Superseded, ne tyliai ištrinamas. Nauja renewal/Admin expiry versija senus pažymi tame pačiame business tx, naujų teisėtų receipts neslopina. Perpetual / unavailable / suspended skip. Runstate su timestamp/outcome/generated/cursor; batch 200 round-robin neduoda blocked savininkams užlaikyti vėlesnių licencijų. Manual CSRF Admin POST ir configurable PeriodicTimer worker; default disabled, Testing disabled, testuoja tiesiogiai su valdomu laiku. Audit system/manual actor be key. CSV/renewal/Reminder SQL rizikoms SQLite tests, ne in-memory provider.

## D034. Owner key rotation ir galutinis matavimas

Po 149/149 ir 4849 įvykdyta sąlyginė apimtis. Stage generator vienas Create/Rotate, secret once/hash-only, keep/reduce scopes. Old key immediate revoke arba15/60min overlap iki ankstesnio expiry; replacement išlaiko pradinį expiry. Unique ReplacesKeyId+SQLite tx, concurrent/replay nekuria papildomo replacement. Revoke-all explicit checkbox+CSRF+owner/active account, lifecycle audit be secret/hash. API auth policies/rate perowner nepakinta. Metodika tools/Measure nepakeista;5004 kvalifikuojamos,3934 be brace-only;951 / 756 eilučių augimas nuo 4053 / 3178, naudojamos struktūrinės eilutės aiškiai atskirtos. Jokio claim5000 be skliaustų. Naujos schemos tik po verifiedbeforebackup ir po taikymo33 senų lentelių hash patikros.


## D035. Naujas UX ir neutrali pirkimo terminija

2026-12-14 naudotojas aiškiai pakeitė senus matomos akademinės/simulated-payment kopijos ir cover valdymo draudimus. English UI lieka autoritetingas. Place order sukuria Unpaid, Confirm purchase užbaigia esamą techninį mock payment, Confirmed nereiškia realaus provider/card įvykio. Techninis apribojimas lieka README. Download attempts / Downloads used skaičiuoja pradėtus bandymus, ne patvirtintus gavimus; accessible details pateikia tikslią vieno bandymo taisyklę. Stored enum/audit/API nepervadinami. Product.Kind lieka vienas Product type laukas, ne tag sistema; compatibility optional/generic, ankstesnis turinys saugomas.

Vieno produkto Admin combobox progressive enhancement ant native select, bounded Admin-only endpoint, selected option išlaikoma už pirmų100, typing nekeičia pasirinkimo ar report submit. Optional All products, explicit Apply, loading/no-results/failure, arrows/Enter/Escape/focus; customer duomenys neatsiduria public paieškoje. Vienos licencijos limitas ne plano pakeitimas.

## D036. Public promotional media atskirta nuo private ZIP

ProductMedia + Product.MediaRevision concurrency; cover draft ir paskelbta cover versija gali egzistuoti kartu. Naujas draft nenuima esamo cover; public pakeitimas tik aiškiai Publish. General product edit CoverPath neliečia. Gallery iki10; visos mutacijos tik Admin/CSRF/audit, public GET tik published available product, unpublished preview tik Admin/no-store. Server filenames / nosniff / valid content types / video ranges; private ZIP kontrolė / no-range / kvota nekeičiama.

PublicMedia:RootPath už repo/Web ir atskirai nuo FileStorage:RootPath, default LocalApplicationData/CreatorVault/PublicMedia. JPEG/PNG/WebP10MB, GIF20MB, MP4/WebM100MB, request101MB; mažesnės ZIP content/form ribos paliekamos. SkiaSharp4.159.0 MIT ir Linux native assets; TagLibSharp2.3.0 LGPL container parser, be paid service/transcoding. Images re-encode WebP, GIF static poster ir bounded frames, image decode concurrency2/dimensions24MP; video stream į diską, MP4 box / WebM DocType ir parser checks. DB commit prieš old cleanup; reference check neleidžia pašalinti kitos eilutės failo; new rollback cleanup. OS-locked orphan safe logged. Crash recovery/orphan sweeper į šią apimtį neįtrauktas. Public video controls/inline/preload none, lazy source; GIF tik explicit Play, todėl reduced motion static.

## D037. EUR-base ECB konversija ir priimtos kainos kopija

Šis sprendimas **pakeičia ankstesnį „No currency conversion“ / FX draudimą D022/D029**, ne kuponų currency apribojimus. Tik EUR/USD/GBP, precision2. Manual=0 išlaiko senas eilutes ir 0/free, Automatic=1 naudoja EUR, Unavailable=2 aiškiai draudžia; absent taip pat unavailable. Migracija neįjungia Auto seniems missing ir nekeičia istorinių sumų. Naujos formos gali siūlyti Auto target. Manual target gali veikti be EUR; Auto be EUR/priimtino kurso neveikia. Vienas CurrencyCatalog resolver ir vienas immutable rate set per quote/request; užsakymo transakcijoje prieš kainos tikrinimą rinkinys pakartotinai paimamas iš DB, kad ankstyvas request preload neužmaskuotų naujo kurso; kainos suapvalinamos minor units midpoint AwayFromZero prieš agregavimą; bundle suma tiksli. Read-only JS preview naudoja decimal BigInt, ne floating money. Fingerprint tikrina mokėtiną kainą/terms, order item/renewal snapshot saugo conversion source/date/rate/base/provenance; unpaid/paid niekada nepervertinami. Reports/API istorinės sumos lieka savo ISO, nėra valiutų sumavimo.

Frankfurter v2 oficialus ECB provider maršrutas, anonymous server HTTP15s/32KB/validated two same-date positive decimal rates. Immutable DB sets ir atskiras last refresh status; fail nekeičia paskutinio good set. MaximumAgeDays default7 UTC calendar days, future data nepriimama. Admin GET/POST refresh su CSRF/audit; ExchangeRates:RefreshEnabled=true / RefreshMinutes360, Testing išjungtas. Nėra HTTP ar DB price lookup Razor cikluose. Fake HTTP/controlled time testai; real request tik atskira formatų patikra.

Preference: explicit DB customer choice arba anonymous cookie; automatinė browser locale region suggestion tik be explicit choice, neutral/ambiguous/unsupported→EUR. Existing full cart currency turi būti išsaugota; manual switch tik per bendrą cart/coupon validaciją, auto preference reset krepšelio nemutuoja. Istorinių orders preference neliečia. Jokio IP-geolocation ar PII rate provider.


## D038. Automatic valiuta naudoja browser laiko juostos užuominą

2026-12-14 en-GB nereiškia, kad klientas gyvena JK. Be explicit preference naršyklės regional IANA time zone patikslina kalbos užuominą: Europe/Vilnius/Europe region fallback EUR, London GBP, atpažintos US zonos USD. UTC, netinkama ar neatpažinta regioninė užuomina palieka ankstesnį Accept-Language fallback. Tai nėra fizinės vietos ar rezidavimo nustatymas; nėra geolocation, IP lookup ar external personal data request. Explicit preference ir esamo populated cart currency išlaiko prioritetą.

Esamas antiforgery POST /currency detectOnly saugo tik bounded browser hint30dHttpOnlycookie, niekada nekeičia account preference / cart / order. JS vieną kartą suderina hint ir perkrauna tik Automatic; pasikeitus rankiniam pasirinkimui ar jau submitting checkout neperkrauna. Cookies/JS nebuvimo atveju išlieka locale fallback ir manual EUR/USD/GBP. UI English, select padding-inline-end2.5rem/min-width12rem palieka vietą Bootstrap rodyklei. Tests: en-GB/Vilnius, owner/manual/cart/CSRF ir tikras Edge1440/1024/768/390. Be migracijos.


## D039. Esamų media revision remontas tik nauja duomenų migracija

2026-12-14 AddPublicMediaAndExchangePricing backfill tik seed1–3 paliko kitus senus products su blank revision; MVC implicit Required pagrįstai atmetė tikrą blank iš formos. BackfillProductMediaRevisions tik netinkamiems null/empty/whitespace suteikia random32hex, nepaliečia valid tokens ir nėra runtime GET/POST fallback. SQLite trim su visu .NET whitespace sąrašu, nes default trim pašalina tik ASCII space. Repair idempotent, Down nekuria blank / invalid revision iš naujo. New Product initializer "initial" jau valid, nekeičiamas į dinaminį seed token. MediaForm Required explicit, DB IsConcurrencyToken ir stale compare išlieka. Teste p7 kuriamas prieš media schema, migracijos, real admin hidden token / multipart cover+GIF / stale token rejection per independent contexts/requests. Taikyta tik po atskiro verified backup; originali migracija neperrašyta.
