# Projekto būsena

## UX ir kelių valiutų kainodara prieš C — užbaigta

2026-12-08 (Europe/Vilnius). Pradinis Git medis švarus, HEAD df210bd, SDK 10.0.401. A / B funkcijos, angliška UI ir graphite / violet stilius išsaugoti. Šis papildomas pavedimas įgyvendintas; C nepradėtas, commit / push / merge neatlikti.

### Kas pakeista

- **Admin unread:** asmeninė DB AdminSeenItem būsena kiekvienam administratoriui. Support badge skaičiuoja skirtingus pokalbius su dar nematyta kliento pradine žinute arba vėlesniu atsakymu, o ne visas žinutes. Reviews — tik nematyti Pending, nepašalinti atsiliepimai. Matytas Pending lieka darbo eilėje; approve / reject / delete iš badge pašalinami. List GET ir detail GET nekeičia read būsenos. Matomo individualaus detail CSRF POST patvirtina tik renderintą versiją; nauja vėlesnė veikla vėl unread, senas / pakartotas ack jos nepaslepia. Be JS yra Mark this item as viewed forma. 0 slepiama, >99 rodoma 99+; vienodas sąrašų unread stilius, jokių DB query Razor cikluose. Navigacija, ack ir lango / tab focus atnaujina skaičius read-only GET, be WebSockets / periodinio polling.
- **Download reset:** pradžia iš Library / License details, klientas mato produkto vardą, planą ir usage; įveda tik priežastį, ne ID. Dubliams grąžinamas esamas pending pokalbis; Library turi View reset request. Santrauka virš pokalbio aiškiai skiria Pending / Approved / Declined sprendimą ir Conversation status. Approved turi Go to My Library; Declined rodo atskirą CustomerMessage. Admin mato klientą, produktą, skaitiklį, pradinę priežastį ir atskirus approve / decline veiksmus su paaiškintomis pasekmėmis. Vidinis DecisionReason nerodomas klientui ir nekopijuojamas į DecisionMessage (įskaitant istorinius įrašus). Vienas sprendimo pranešimas su produktu, outcome ir nuoroda; ownership / dedup / atominis vienkartinis reset išlaikyti.
- **Cart / checkout:** SVG cart ikona ir autoritetingas DB item count visoje navigacijoje / mobile; po Add trumpa žinutė su View cart. Cart rodo subtotal, pritaikytą coupon / discount, total ir ISO kodą; ta pati PricingService kaip checkout ir order creation. Coupon error prie lauko; Remove coupon tik esant kodui, tuščias / netinkamas cart neleidžia checkout, galima Clear. Checkout dviejų kolonų / mobile stack, produktai su planu ir lygiuotomis kainomis, atskira santrauka, Back to Cart ir trumpa imitacijos žyma. Create unpaid order → Complete simulated payment aiškiai nusako veiksmą. Nerenkami kortelių / billing duomenys.
- **Pasiūlymo patvirtinimas:** DataProtection review token susietas su kliento ID / product-or-cart / currency / kainų, plano, prekių ir kupono fingerprint, galioja 30 min. POST serveris iš naujo skaičiuoja tame pačiame SQLite sandoryje; pasikeitimas rodo naują sumą ir reikalauja naujo patvirtinimo, nekuria order už kitą sumą tyliai. Token negali būti praleistas ar panaudotas kito kliento. GUID idempotency, pay/pay / pay/cancel, kupono limitų konkurencija ir licencijų išdavimas išlaikyti. Senas EUR GetCheckout kontraktas tik suderinamumo delegatas į tą pačią PricingService, ne antra kainodara.
- **Admin formos:** kupono Code and discount / Applies to / Schedule / Usage limits / Administrative reason; All products / Specific product / Specific category, pavadinimų selectors ir ribota paieška, dinaminis % / currency value label, inline errors / preview, įvesties išlaikymas, Save / Cancel. No expiry / Unlimited aiškūs pasirinkimai; vietinio schedule zona parenkama aiškiai, konvertuojama TimeZoneInfo į UTC, atmetami DST dviprasmiai / praleisti laikai ir end <= start. Produktų category / plan / grant bei licencijų / istorijos filtrai taip pat rodo pavadinimus. Planų galiojimas turi aiškų No expiry pasirinkimą. Sisteminiai Uncategorized / Standard / Presets fallback rodomi angliškai; saugomi vartotojų pavadinimai / aprašai / release notes neperrašyti.
- **Tikros kainos EUR / USD / GBP:** kiekvienai administratorius suveda atskirą kainą; blank = unavailable, 0 = free. CurrencyCatalog ir Currencies:Supported konfigūracija, jokio FX ar EUR kopijavimo. EUR išlaikytas vieninteliame Products.Price INTEGER stulpelyje su HasEurPrice, kitos valiutos vienoje ProductPrice (ProductId,Currency) eilutėje / INTEGER AmountMinor; EUR eilutę tame rinkinyje draudžia DB check. ISO kodai rodomi Store, cart, checkout ir istoriniuose order. Prisijungus DB CartState.Currency autoritetinga, anoniminiam storefront pasirinkimui cookie. Keičiant valiutą visas cart perskaičiuojamas, coupon tikrinamas; trūkstama bet kurio produkto kaina ar netinkamas kuponas palieka ankstesnę valiutą ir rodo priežastį. Order.Currency ir pinigų / plano kopijos nekinta keičiant kainas ar pasirinkimą. Fiksuoti coupon turi savo Currency, minimumai — MinimumCurrency; senieji lieka EUR. Procentiniai be minimumo galioja per palaikomas valiutas. Skirtingos valiutos nesumuojamos.

Pagrindiniai failai: Core/StorefrontUx.cs ir Commerce / Product / Order / Support / Review; Services/CurrencyCatalog, CurrencySelection, PricingService, CheckoutReviewService, CartService, AdminActivityService, NamedChoicesService; Purchase / Coupon / Support / Review / LicenseAdmin integracijos; nauji Activity / Options / Currency endpointai, Razor shared checkout / summary / badge / ack / selector, esamos Views / CSS / JS. Tests/StorefrontUxTests.cs turi 10 naujų atvejų. Sprendimai D022–D024 [DECISIONS](DECISIONS.md); AGENTS ir abu planai atnaujinti būsimiems C API / reports, su Currency ir draudimu sudėti skirtingų valiutų sumas.

### Atliktos patikros

- `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj --no-restore`: **0 klaidų / įspėjimų**.
- `dotnet test .\Tests\LicenseManager.Tests.csproj --no-restore`: **124 praėjo, 0 nepraėjo, 0 praleista** (114 ankstesni + 10 nauji). Galutinės viso rinkinio patikros atliktos po pakeitimų; SQLite / HTTP tik laikini duomenys / ZIP / netikri naudotojai. Ankstesni testai nepanaikinti; reset decline / vieno notification / English fallback ir review-token HTML helper lūkesčiai pritaikyti naujam elgesiui. Tarpiniai nepavykę bandymai (senų lūkesčių, konfigūracijos array binding dublių, LT label) sutvarkyti, nelaikomi sėkmingais.
- Tikrinta: per-Admin seen / list ir detail GET be read write / CSRF ack / nauja veikla ir pasenęs ack / completed review iš badge; cart count, bendros sumos, apply / remove / clear; currency switch su free / missing price ir coupon; fixed / minimum currency; pavadinimų scope ir UTC konversija; price / currency pasikeitimas ir owner-bound / mandatory review token; istorinis EUR / USD order; reset viešos žinutės / vidinės priežasties atskyrimas. Išlaikyti ankstesni purchase, coupon last-use race, pay/pay / pay/cancel, reset approve race / replay ir owner / CSRF / atomic quota / ticket replay / ZIP regresijų testai.
- **Edge 1440x1000 ir 390x844:** per Admin UI nustatytos skirtingos kainos, sukurtas procentinis ir fixed USD coupon be ID įvedimo; cart badge po add / remove, matomos subtotal / discount / total; EUR 104.00 −10% =93.60, USD 130.00 −10 USD =120.00; sutampančios cart / checkout / order sumos ir senas EUR order po USD pasirinkimo. Trūkstama GBP kaina neleido pakeisti viso cart iš USD. Du skirtingi Admin: new review → badge → individualus detail ack (Pending lieka) → moderation; new reset → badge → customer replies (du atsakymai = vienas pokalbis) → detail / approval → named notification → tikras Library ZIP su SHA-256 sutapimu. Vidinis tekstas klientui neprieinamas. Mobile be horizontalaus perpildymo, currency selector Tab → Enter realiai pateikia pasirinkimą. JS klaidų nenustatyta, vaizdai vizualiai peržiūrėti.
- Scenarijai ir nuotraukos: `%TEMP%\CreatorVault-currency-browser-7dd36ad530c641dfaa800b0b005acc64` (check.mjs, checkout-desktop.png, coupon-desktop.png, reset-admin-desktop.png, reset-customer-desktop.png, mobile-navigation.png, admin-*-mobile.png). Visi savo serveriai sustabdyti. Helper restore / localhost Edge naudotas oficialus techninių leidimų mechanizmas; saugumo nustatymai / DataProtection raktai nekeisti, produkcinių paketų nepridėta.
- `dotnet ef migrations has-pending-model-changes ... --no-build`: pokyčių nėra; `git diff --check` klaidų nėra. Runtime actual-endpoints.csv eksportuotas: **98 MVC įrašai** (+6), įskaitant Home / HEAD, ne 98 atskirų pilnų modulių teiginys. Nauji: currency POST, cart clear POST, Admin unread GET / seen POST, product choices GET, review detail GET. C integracijų API nepradėta.
- Roslyn: Core 16 failų, 572 fizinės / 492 kodo; Web be migracijų 76, 3378 / 3047; suma **3950 / 3539**, be vien skliaustų 2748. Tests 2235 / 2027; migracijos+snapshot 15057 / 11517; console 128 / 109 atskirai. Be Razor / CSS / JS / tools / generated / bin / obj. Tai šaltinio matavimas; legacy EUR suderinamumo delegatas ir jo VM yra išlaikytas kontraktas, ne naujas UI funkcionalumas. 5000+ neskelbiama pasiektu.

### Migracija ir išsaugoti duomenys

Prieš taikymą patikrinti procesai: susijusio Web serverio nebuvo; savo laikini serveriai sustabdyti, naudotojo proceso stabdyti neprireikė. CIM sandbox Access denied išspręstas oficialia read-only užklausa, ne OS teisių keitimu. SQLite backup API nuosekli kopija `%TEMP%\LicenseManager.Practice-backups\before-ux-currency-20261207T235720Z.db`; integrity_check ir foreign_key_check sėkmingi.

Pritaikyta **20261207234417_AddCurrencyAndAdminActivity**: tik pridėtinės lentelės / stulpeliai, EUR default istorijai / coupon / cart, pradinės customer activity iš esamų kliento žinučių. Senos taikytos migracijos neperrašytos, DB netrinta, USD / GBP kainos nepasėtos ir nekopijuotos. Po migravimo visų **25 ankstesnių lentelių** senų stulpelių / eilučių kontrolinės sumos sutampa su kopija, įskaitant EUR kainas / order / coupon sumas / pavadinimus / aprašus / ZIP metaduomenis; integrity / FK vėl sėkmingi. Privatūs ZIP ir DataProtection failai neliesti. Atskirame teste migracija iš paskutinės B schemos išsaugo istorines sumas, EUR ir vidinių priežasčių privatumą.

### Rankinė patikra (siūloma su jūsų paskyromis)

1. `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --launch-profile https`; bazė **https://localhost:7001**. Admin `/admin/products` → testinio produkto Edit (`/admin/products/{id}/edit`): įrašyk atskiras EUR / USD / GBP kainas. Kitam palik GBP blank. Patikrink, kad 0 ir blank rodomi skirtingai; kategorija / planas pasirenkami vardais. Migracijos kartoti nereikia, ji jau pritaikyta.
2. Admin `/admin/coupons/create`: Code `UX10`, Percentage, `10`, All products, minimum `0`, Immediately / No expiry, Unlimited ir Reason → Save coupon. Sukurk `USD5`, Fixed, USD `5`, Specific product pagal vardą; pridėjęs minimumą pasirink tą pačią USD. Edit iš `/admin/coupons` išlaiko reikšmes; pabandyk >100% ar end <= start — turi grįžti klaidos su įvestais laukais.
3. Klientu `/Products`: EUR → Set currency, Add to cart keliems produktams; matysi ikoną / skaičių ir View cart. `/cart`: apply / remove `UX10`, palygink visas sumas; Remove / Clear keičia skaičių. `/checkout`: Create unpaid order, tada gautame `/Orders/Details/{orderId}` — Complete simulated payment. Sumos / valiuta sutampa; iki mokėjimo būsena Pending, po jo licencijos ir count 0. Jei tarp checkout ir Create Admin pakeičia kainą, pirmas POST turi parodyti naują sumą ir prašyti patvirtinti dar kartą.
4. Store pasirink USD, pridėk kainas USD turinčius produktus ir pritaikyk `USD5`; palygink cart / checkout / naują USD order. Senasis EUR order turi likti EUR su ta pačia suma. Jei bent viena cart prekė neturi GBP kainos, GBP → Set currency turi palikti USD ir įvardyti prekę. EUR fixed coupon USD cart turi rodyti klaidą prie coupon lauko.
5. Pirkto produkto `/products/{id}` pateik review. Dviem skirtingomis Admin paskyromis (atskiri profiliai) atverk `/admin/reviews`: badge 1 ir Unseen. Vien list nepanaikina; pirmu Admin atverk `/admin/reviews/{reviewId}` — šiam badge dingsta, Pending lieka, kitam Admin neatžymima. Approve / reject išima iš badge abiem; kliento edit vėl Pending ir unseen.
6. Kliento `/Licenses` pasiek testinės licencijos limitą ir Request download reset. Rodomas produkto / plano / usage kontekstas, įvedama tik priežastis. Pending prašymas nukreipia į `/support/{ticketId}`, pakartotinė pradžia į tą patį request. Admin `/admin/support` → detail, patikrink skaitiklį / klientą / priežastį; du customer replies duoda vieną unseen pokalbį. Approve reset su vidine priežastimi ir atskira kliento žinute; klientas `/notifications` → request → Approved → Go to My Library → Download ZIP. Decline reikalauja kliento paaiškinimo; vidinė priežastis neturi būti matoma. Conversation status yra atskiras.
7. 390 px langas: mobilus meniu, cart badge, currency select / Set currency su Tab ir Enter, Admin formų sąlyginiai laukai. Jei JS išjungtas, individualus Admin detail turi Mark this item as viewed POST mygtuką. Tikri {id} / {orderId} / {reviewId} / {ticketId} gaunami iš atitinkamų jūsų UI nuorodų; automatinių testų paskyros / ID į vietinę DB neįkelti.

**Ribos:** jūsų asmeninės paskyros automatikoje nenaudotos, production / proxy / multi-instance nebandyti. Dabartinės konfigūruojamos valiutos turi 2 minor-unit skaitmenis; kitokios precision reikalautų atskiro pinigų kontrakto pakeitimo. Trūkstamoms USD / GBP kainoms būtinas Admin įvedimas. Esamiems sprendimams be DecisionMessage rodomas saugus bendras tekstas, vidinės priežasties neatspėjame. Be JS conditional formos matomos plačiau, preview neatsinaujina, o read ack yra rankinis POST. Mokėjimas imituotas, kvota skaičiuoja perdavimo pradžias, ne patvirtintus pilnus failus. Toliau — istorija; dabartinė būsena šiame skyriuje.

## B blokas (promptai 8–13) — užbaigtas

2026-12-08 (Europe/Vilnius). A ir UI naudotojas patikrino prieš šį pavedimą. Pradinis Git medis buvo švarus, HEAD 8e1b64b, SDK 10.0.401. Visas B įgyvendintas nuosekliai, C nepradėtas; commit / push / merge neatlikti. Angliška kompaktiška UI, My Library tiesioginis ZIP ir upload → draft → publish išsaugoti.

### Įgyvendinta

- **Krepšelis / kainodara:** DB krepšelis tik savininkui, po vieną produktą, iki 100; Add / Remove, Cart ir checkout UI. Buy now išliko, naudoja tą pačią PricingService. Vienintelės pinigų reikšmės DB yra INTEGER EUR centai su decimal konverteriu ir AwayFromZero apvalinimu. Užsakymas kopijuoja pavadinimą, kainą, kategoriją ir plano taisykles. Checkout GUID + kliento unikalus indeksas ir transakcija grąžina tą patį order pakartojus / konkuruojant. Mokėjimas išduoda visas licencijas ir pašalina tik užfiksuotų CartItem ID eilutes; naujesnis krepšelis išsaugomas. Ištuštėjusiam krepšeliui pašalinamas tas pats pritaikytas kuponas, neperrašant kito vėliau pasirinkto kodo.
- **Kuponai:** Admin create / edit / activate / deactivate su priežastimi bei auditu. Normalizuotas unikalus kodas, procentinė / fiksuota EUR nuolaida, aktyvumas, UTC datos, minimali suma, globalus / kliento limitas, produkto / kategorijos apribojimai. Pasiūlymo taisyklių / nuolaidos kopija Pending order, patikra mokėjimo metu; pasikeitus sąlygoms suma tyliai nekeičiama. Redemption, mokėjimas, licencijos, pranešimas ir krepšelis vienoje SQLite transakcijoje, be antro panaudojimo per replay.
- **Klientai / teisės:** Admin paieška, puslapiuojami užsakymai / licencijos / support, lock / unlock / Admin-Client rolės ir auditas. Identity išlaikyta. Kiekviena cookie užklausa tikrina DB paskyros būseną / atnaujina roles; atsisiuntimo ir mokėjimo paslaugos taip pat tikrina AccountAccess. Draudžiama blokuoti save / pašalinti savo Admin prieigą ar paskutinį aktyvų Admin; lygiagrečių pakeitimų apsauga SQLite transakcijoje.
- **Support / DownloadReset:** savi tekstiniai pokalbiai, paieška, filtrai, sąrašų / žinučių puslapiavimas, atsakymas / uždarymas. Admin eilė / atsakymai / būsenos / approve / reject su auditu. Reset tik pasiektam teigiamam limitui aktyvioje nepasibaigusioje savo licencijoje; viena laukianti užklausa licencijai DB indeksu. Sprendimas, bendros LicenseAdminService reset, auditai ir pranešimai atominiu būdu. Pakartotas / lygiagretus sprendimas neatstato vėliau sunaudotos kvotos. Request download reset pasiekiamas iš Library / License details, kitiems atvejams Get help.
- **Pranešimai:** tikri DB įvykiai po payment / publish / licencijos pakeitimų / Admin support atsakymo / reset sprendimo. Account meniu neskaitytų kiekis ir Notifications, savas read / read-all, filtrai / puslapiavimas. Unikalus recipient-event raktas, vienas release pranešimas savininkui su keliomis licencijomis. QueueAsync neatlieka SaveChanges; publikavimo SQL vykdomas esamoje transakcijoje.
- **Atsiliepimai:** tik apmokėto Purchase pirkėjui (AdminGrant nepakanka), rating 1–5, iki 2000 simbolių, viena aktyvi eilutė klientui / produktui DB. Savininko edit / soft delete, Pending po redagavimo; Admin approve / reject su priežastimi ir auditu. Viešas kiekis / vidurkis / puslapiai tik Approved ir nepašalinti. Produktų puslapiai rodo tikrus duomenis ir savą formą.

Pagrindiniai failai: Core/Commerce.cs, Support.cs, Notification.cs, Review.cs ir Order / OrderItem / License kopijos; Web/Services/PricingService, CartService, CouponService, CustomerService, AccountAccess, SupportService, NotificationService, ReviewService; esamų Purchase / LicenseAdmin / Release / Download paslaugų integracijos; klientų ir Admin Controllers / Views, bendra navigacija / CSS. Naujos Tests/CartTests, CouponTests, CustomerTests, SupportTests, NotificationTests, ReviewTests; ankstesnės apsaugos išsaugotos. Sprendimai D018–D021: [DECISIONS](DECISIONS.md).

### Tikros patikros

- `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj --no-restore`: **0 klaidų, 0 įspėjimų** (įprastas build šiame B bloke veikė).
- `dotnet test .\Tests\LicenseManager.Tests.csproj --no-restore`: **114 praėjo, 0 nepraėjo, 0 praleista**, galutinis pakartojimas po naršyklėje aptiktų pataisų. 88 ankstesni + 26 nauji atvejai. SQLite / HTTP tik su laikinomis bazėmis, ZIP ir netikromis paskyromis.
- Patikrinta: kainos / kliento klastojimas, snapshot po produkto / plano pakeitimo, checkout race, pay/pay ir pay/cancel, kupono globalus / kliento limitas bei paskutinis panaudojimas, mokėjimo / audit / notification rollback, svetimi ID / CSRF, esamų sesijų blokavimas ir dviejų Admin rolės race, reset approve race / replay po panaudojimo / reject / close, pranešimų ownership / dedup / jokio ankstyvo save, review eligibility / unikalumas / edit / delete / moderavimas. Visos A download kvotos / bilieto replay / konkurencijos / trūkstamo failo / expiry / suspend regresijos išlaikytos.
- **Tikra Edge**, 1440x1000 ir 390x844: Admin įkelia / sąmoningai publikuoja du ZIP, sukuria kuponą; klientas perka du produktus su 20% (104.00 → 83.20 EUR), gauna dvi licencijas, tiesiogiai gauna Library ZIP su sutampančiu SHA-256, pasiekia limitą / mato istoriją, pateikia reset; Admin atsako / patvirtina, klientas vėl gauna ZIP; pranešimai / read-all, atsiliepimas / approve, blokavimas / unblock, savininko 404, aktyvios naujos Admin sekcijos. Mobilūs puslapiai be horizontalaus perpildymo; Tab su fokusu → Enter atsisiunčia ZIP. Atskirai Account meniu Enter → ArrowDown → Enter atidaro Notifications po pilno mobile collapse išsiskleidimo. JS klaidų nenustatyta. Ekrano nuotraukos vizualiai peržiūrėtos.
- Naršyklė aptiko ir padėjo ištaisyti formų GET/POST URL generavimą (coupon / support) ir Admin klientų sąrašo rikiavimo projekciją; pridėtos HTTP regresijos. Pradiniai nepavykę bandymai nelaikomi sėkmingais. Pirmos laikino helper restore patikros tinklą ribojo sandbox; per oficialų mechanizmą pakartotas restore / build pavyko, naujų produkcinių paketų nepridėta.
- `dotnet ef migrations has-pending-model-changes ... --no-build`: modelio pokyčių nėra. `git diff --check`: klaidų nėra (tik įprasti LF / CRLF įspėjimai).
- Runtime inventorius eksportuotas į actual-endpoints.csv su EXPORT_ENDPOINTS=1: **92 MVC įrašai**, iš jų 3 Home ir 1 HEAD; tai nėra 92 planuotų punktų užbaigimo teiginys. B pridėjo 40; C API / raktai / reports nepradėti. Išlaikyti ankstesni Orders / Licenses adresai.
- Roslyn matavimas: Core 15 failų, 548 fizinės / 469 kodo; Web be migracijų 65, 2935 / 2625; suma **3483 / 3094**, be vien skliaustų 2397. Tests 2052 / 1853; migracijos+snapshot 13345 / 10212; console 128 / 109 atskirai. Razor / CSS / JS / tools / generated / bin / obj neįskaičiuojami. 5000+ tikslas šiame bloke neskelbiamas pasiektu.

### Schema ir duomenys

Prieš taikymą patikrinta: susijusio LicenseManager.Web serverio nebuvo; jokio naudotojo proceso stabdyti neprireikė. SQLite backup API sukurta nuosekli kopija `%TEMP%\LicenseManager.Practice-backups\before-block-b-20261207T225223Z.db`, integrity_check / foreign_key_check sėkmingi. Pritaikytos tik penkios naujos migracijos:

1. 20261207222010_AddCartAndMoneySnapshots
2. 20261207222807_AddCoupons
3. 20261207223520_AddSupport
4. 20261207224108_AddNotifications
5. 20261207224445_AddReviews

Po taikymo visų 17 ankstesnių lentelių senų stulpelių / eilučių kontrolinės sumos sutapo su kopija (kainos normalizuotos centais), integrity_check / foreign_key_check sėkmingi, kainų DB tipas INTEGER. SQLite rebuild SQL įspėjimai neišjungti; SQL peržiūra ir atskiras senos schemos migracijos testas atlikti. Taikytos senos migracijos neperrašytos, DB neištrinta; ZIP ir DataProtection raktai neliesti. Senų order pavadinimų backfill naudoja esamą pavadinimą migracijos metu; tikrų ankstesnių pavadinimų istorijos A nesaugojo, todėl ji neišgalvota.

Laikini naršyklės scenarijai / nuotraukos: `%TEMP%\CreatorVault-block-b-browser-3d14f1ebcb89483cac67dcf49f07f5e2` (check.mjs, mobile.mjs, library-desktop.png, library-mobile.png, mobile-menu-confirmed.png, support-admin-desktop.png, admin-*-mobile.png). Visi šios užduoties testiniai serveriai sustabdyti.

### Rankinė patikra (siūloma, ne atlikta su jūsų paskyromis)

1. Paleisk `dotnet run --project .\LicenseManager.Web\LicenseManager.Web.csproj --launch-profile https`. Bazinis adresas `https://localhost:7001` (naudok terminalo adresą, jei profilis pakeistas). Su Admin `/admin/coupons/create`: Code `CHECK10`, Percentage, Value `10`, Global limit `10`, Per-customer limit `1`, Reason; Save coupon. `/admin/coupons` gali redaguoti / išjungti / įjungti su priežastimi.
2. Su klientu `/Products`: pridėk bent du produktus per Add to cart. `/cart`: pritaikyk `CHECK10`, Checkout → `/checkout`; Create order → `/Orders/Details/{orderId}`, patikrink sumą / License terms ir Simulate payment. Grįžus į order pakartotas payment nekuria licencijų antrą kartą.
3. `/Licenses`: turi būti visi pirkiniai ir tiesioginis Download ZIP. Naudok Published ZIP turintį produktą; Draft lieka neprieinamas. Atsisiųsk ir atnaujink puslapį: skaitiklis skaičiuoja perdavimo pradžias; vien filtravimas / atnaujinimas jo nekeičia. License details nuorodos `/Licenses/Details/{licenseId}` gale rasi licencijos ID.
4. Testiniam pirkiniui pasiek limitą (arba Admin `/admin/licenses/{licenseId}` pakeisk limitą su Reason). Kliento Library → Request download reset, užpildyk subject / message → Send request. Admin `/admin/support` → tas pokalbis → Send reply, įrašyk Reason → Approve reset. Klientu vėl Download ZIP. Pakartotas sprendimas neturi nurašyti naujai sunaudoto limito; istorija `/downloads/history`, auditas `/admin/audit`.
5. Account → Notifications (`/notifications`): pirkimo, atsakymo / sprendimo ir licencijos reset įvykiai; Mark as read / Mark all as read. Pirkto produkto `/products/{productId}` apačioje Submit review; Admin `/admin/reviews` → Reason → Approve review. Produkto viešas vidurkis atsiranda; savas Update review grąžina Pending ir išima iš viešo vidurkio.
6. Admin `/admin/customers`: surask testinį klientą, atverk `/admin/customers/{userId}` ir Block account su Reason. Jo jau atidaryta sesija per kitą privatų request turi nukreipti prisijungti; Unblock account leidžia vėl prisijungti. Antra kliento paskyra (atskiras privatus langas) neturi atverti pirmos `/Licenses/Details/{licenseId}`, `/Orders/Details/{orderId}` ar `/support/{ticketId}`. Patikrink 390 px langą, mobilų meniu, Account ir Tab / Enter veiksmus.

{orderId}, {licenseId}, {productId}, {userId}, {ticketId} pakeisk tikrais savo testinio scenarijaus ID iš atitinkamų nuorodų; automatinių testų ID ar paskyros į vietinę DB neįkelti.

Neatlikta su jūsų asmeninėmis paskyromis; production / reverse proxy / kelios instancijos nebandytos. Mokėjimas tebėra imitacija; SMTP / priedų / API / ataskaitų nėra šiame B (C nepradėtas). Ilgai užrakinta DB gali paprašyti kartoti; nutrūkęs perdavimas kvotos automatiškai negrąžina. Ankstesnės būsenos ir tarpinių B patikrų įrašai žemiau — istorija, dabartinė būsena yra šis skyrius.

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

### B8 užbaigta — 2026-12-08

DB krepšelis, bendra PricingService, EUR centų konversija, užsakymo pavadinimo / kainos / plano kopijos ir checkout raktas įgyvendinti. Web build 0 klaidų / įspėjimų; 93/93 testai. actual-endpoints eksportuotas. AddCartAndMoneySnapshots su peržiūrėtu SQL dar nepritaikyta vietinei DB. Aktyvus kitas žingsnis: kuponai ir atominis panaudojimas. Naujausios žinios turi pirmenybę prieš pradžios įrašą.

### B9 užbaigta — 2026-12-08

Kuponų Admin formos / auditas ir krepšelio taikymas prijungti. Procentiniai / fiksuoti centai, datos, min suma, produkto / kategorijos, globalios / kliento ribos; Pending pasiūlymas tikrinamas dar kartą. SQLite mokėjimas serializuoja kuponą / licencijas / būseną / krepšelį. Build 0 klaidų / įspėjimų; 97/97 testai, paskutinio kupono race ir rollback patikrinti. Centų migracijos testas išsaugo pakeistas seed / eilutės kainas. AddCoupons vietinei DB dar netaikyta; inventorius eksportuotas. Aktyvu: klientai / rolės / esamų sesijų blokavimas.

### B10 užbaigta — 2026-12-08

Admin klientų paieška / puslapiuojamos detalės, audituoti lock / unlock / Admin-Client rolės veiksmai. Identity išlaikyta; kiekvienos cookie užklausos ir download / mokėjimo paslaugų aktyvumo patikra. SQLite transakcija saugo paskutinį aktyvų Admin ir savos prieigos draudimą. Build sėkmingas; 100/100 testai, esamos sesijos blokavimas ir dviejų Admin lygiagretus demotion patikrinti. Naujos schemos nereikėjo; inventorius eksportuotas. Aktyvu: Support ir vienkartiniai DownloadReset sprendimai.

### B11 užbaigta — 2026-12-08

Support pokalbiai / filtrai / pranešimų puslapiavimas, General ir DownloadReset, savininkas ir Admin eilė / atsakymai / būsenos prijungti. Unikalus laukiantis reset prašymas licencijai; sprendimas, bendros LicenseAdminService reset ir abu auditai vienoje transakcijoje. Lygiagretus approval, replay po naujo panaudojimo ir audit rollback patikrinti. Visas rinkinys: 102 sėkmingi, 1 testo klaida dėl svetimos CSRF formos; testo token pataisytas į teisingo naudotojo. Tikslinis Support + inventoriaus pakartojimas 4/4 sėkmingas; Web build 0 klaidų / įspėjimų. AddSupport vietinei DB dar netaikyta. Aktyvu: DB pranešimai ir tikrų įvykių prijungimas.

### B12 užbaigta — 2026-12-08

DB pranešimai, unread navigacija, savininko read / read-all, įvykių deduplikavimas ir realūs mokėjimo / publish / licencijos / support įvykiai prijungti. Pranešimų metodas nesaugo anksti, rollback patikrintas. Pirma patikra aptiko vienaskaitos EF lentelės ir publikavimo SQL neatitikimą; tik nauja netaikyta Notifications migracija perkurta su aiškiu DbSet pavadinimu. Taikytos senos migracijos neliestos. Web build 0 klaidų / įspėjimų; visas rinkinys 106/106, inventorius eksportuotas. AddNotifications vietinei DB dar netaikyta. Aktyvu: pirkėjų atsiliepimai / moderavimas.

### B13 įgyvendinta — 2026-12-08

Tik apmokėtų Purchase pirkėjų atsiliepimai, viena aktyvi DB eilutė klientui / produktui, savas edit / soft delete, Pending po redagavimo, Admin approve / reject su priežastimi ir auditu. Viešas vidurkis / kiekis tik Approved ir nepašalinti. Build 0 klaidų / įspėjimų; 109/109 visas rinkinys. AddReviews vietinei DB dar netaikyta; inventorius eksportuotas. Aktyvu: galutinė B regresija, naršyklė, patikrinta backup / migracijos. Smulkūs UI help / netinkamo checkout rakto validacijos patobulinimai po 109 testų bus įtraukti į galutinę patikrą. C nepradėtas.

### Galutinė B patikra — vyksta

113/113 regresijos praėjo po papildomų checkout race / kliento kupono ribos / reset rejection / pranešimų įvykių testų. Edge aptiktos Create GET/POST URL generavimo klaidos pataisytos kuponui ir Support; pridėtos form action regresijos. Naršyklė jau pasiekė pirkimą su kuponu, du ZIP, reset, pranešimus ir atsiliepimo patvirtinimą; visas scenarijus dar neįskaitytas, nes testinis page.goto sustojo ties tyčiniu svetimo objekto 404 (taisomas testas).

Prieš vietinę migraciją LicenseManager.Web proceso nerasta; susijęs serveris neveikia. Nuosekli SQLite backup API kopija %TEMP%\LicenseManager.Practice-backups\before-block-b-20261207T225223Z.db, integrity_check ir foreign_key_check sėkmingi, 17 esamų lentelių stulpelių / eilučių kontrolinės sumos išsaugotos už Git ribų. Aktyvu: pritaikyti penkias naujas migracijas ir palyginti duomenis.

### UX / valiutų įgyvendinimo patikra — 2026-12-08

Pagrindiniai pakeitimai sujungti su UI. Web build 0 klaidų / įspėjimų; pirmas papildytas visas rinkinys 121/121. Nauja AddCurrencyAndAdminActivity migracija dar netaikyta vietinei DB, peržiūrėta: tik naujos lentelės / stulpeliai ir esamų customer message activity backfill. EUR išlieka viename esamame Price stulpelyje, kitos valiutos atskiruose INTEGER minor-unit įrašuose; HasEurPrice skiria trūkstamą EUR nuo 0. Aktyvu: papildomos HTTP / migracijos regresijos ir Edge pilnas scenarijus; tik po to verified backup / vietinė migracija. C nepradėtas.

### Kopija ir galutinė schema — 2026-12-08

Susijusio Web serverio nerasta (CIM patikrai prireikė oficialaus read-only leidimo po sandbox Access denied). Testinis serveris sustabdytas. Verified SQLite backup: %TEMP%\LicenseManager.Practice-backups\before-ux-currency-20261207T235720Z.db, integrity / FK sėkmingi, 25 ankstesnių lentelių kontrolinės sumos. Aktyvu: pridėtinės AddCurrencyAndAdminActivity migracijos taikymas ir duomenų palyginimas. Native Edge pilnas scenarijus praėjo; dėl paskutinių papildomų named selector / fallback / focus refresh pakeitimų atliekama galutinė patikra.
