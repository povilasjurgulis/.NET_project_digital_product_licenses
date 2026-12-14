# Projekto tęstinumo žurnalas

## 2026-12-14 — licencijų valdymo pavedimas užbaigtas

Pradinis Git švarus, HEAD ae2ee11, SDK 10.0.401; iš naujo patikrinta bazė build 0/0, 135/135, **4053 used / 3178 be brace-only**. Įgyvendinta stale review Revision abiem sprendimams, renewal offers / atskiri renewal orders / immutable terms / atominis payment / benefit history / reports, CSV server preview / atomic grant per bendrą servisą, Lifecycle / TimeProvider receipts / worker / reminder supersession. Po pagrindinių funkcijų 149/149 ir 4849 matavimas įjungė sąlyginę API key rotation / overlap / revoke-all / audit apimtį. Viskas realiame English MVC UI; A/B/C, private ZIP, owner, CSRF, coupon / currency / bundles / purchase idempotency išsaugoti.

**Galutinė patikra:** Web build **0 errors/warnings**, visas Tests **154/154**, 0 skipped (+19); SQLite concurrency / rollback / stale HTTP / CSV multipart / tamper / owner / reminder controlled time / key rotation. Native Edge **LICENSE_LIFECYCLE_BROWSER_OK** du pilni izoliuoti scenarijai, paskutinis su renewal-history filters: `C:\Users\povil\AppData\Local\Temp\CreatorVault-lifecycle-final-5fca00dd6ca3458f8869e5ca3cf26a2f`. Tikras ZIP SHA-256, key/count išsaugojimas, B lieka Pending po stale Approve, Superseded reminders, CSV warnings / results, real API overlap / revoke-all, desktop 1440×1000 / mobile 390×844 / keyboard / no overflow / JS errors. Screenshots peržiūrėti; savo serveriai sustabdyti. Paskutinė archived-plan / unknown-plan taisyklė final SQLite testuose, normali UI eiga nepakeista.

**Matavimas:** nepakeistu Roslyn **5004 kvalifikuojamos (+951)**, **3934 be brace-only (+756)**, 116 įtrauktų Core/Web failų; 466 DTO/form/record code jau sumoje. **Pagal tą pačią metodiką >5000 pasiekta**, ne teiginys apie 5000 be skliaustų. Runtime **141** (+23) = 65 GET / 72 POST / 1 HEAD / 3 Home ANY; ankstesni 92 funkcijų atitikmenys išliko, mapping / additional routes atskirai. Metrics / inventory / FINAL_REPORT / README / DEMO / DECISIONS atnaujinti.

**DB:** serverio nebuvimas patikrintas. Atskirai verified priešmigracinė SQLite backup API kopija `%TEMP%\LicenseManager.Practice-backups\verified-20261214T003748085897Z.db`, exit 0 / integrity / FK / hashes OK. Tik po to EF komanda. 3 naujos AddRenewalsAndReminders / AddGrantImports / AddApiKeyRotation; istorinio plan ID backfill tik naujame stulpelyje pagal vardą. Self-FK sukelia EF SQLite ApiKey table rebuild (kopijuojami duomenys); sandbox EventLog Access denied užbaigtas oficialiu require_escalated pakartojimu. Po visko **visų 33 ankstesnių lentelių seni stulpeliai / eilutės hash ir count sutampa su before kopija**, integrity / FK OK. Pending model changes nėra. Senos taikytos migracijos, DB / ZIP / DP raktai netrinti / neperrašyti. Ankstesnio 12-08 backup incidento istorija lieka, šiame pavedime procedūra sėkminga.

**Ribos:** production / proxy / load / tikros paskyros nebandytos, worker nelauktas dienomis (processing su valdomu laiku), default disabled / Testing disabled, batch 200 round-robin. Senos licencijos su nepatikimai atpažintu istoriniu planu rodo support paaiškinimą, ID nespėjamas. Dabartinės currency precision=2, simulated payment ir transfer starts ribos išlieka. API overlap max60 min. / ankstesnis expiry; CSV 30 min. preview / 1MB /100rows. Siūlomi tikslūs browser žingsniai FINAL_REPORT / DEMO. **Aktyvus darbas baigtas; kitas žingsnis naudotojo peržiūra ir jo commit. Commit/push/merge neatlikti.**

## Ankstesnė vykdymo istorija (ne aktyvūs nurodymai)


### 2026-12-14 tarpinė pažanga

Stale moderation patikrinta **16/16** (Review + UX), renewal / grant taisyklių **12/12**, CSV / reminder / inventory **8/8**. Pratęsimo order Origin.Renewal, immutable terms / money / currency, ne naujas License; atominis payment/history/audit/notification, count/key nesikeičia, limit didinamas. CSV serveryje saugoma 30 min. admin-bound typed preview, UTF-8/quoted CSV, visa confirm transakcija per bendrą GrantWithinTransactionAsync. Lifecycle / scoped reminders / išjungtas testų worker, expiry-version dedup / superseded read pranešimai. Dvi naujos migracijos sukurtos, **esamai DB dar netaikytos**, nėra jos pakeitimų. Seno plan ID backfill tik tiksliai atpažįstamu istoriniu plano vardu, ne dabartiniu produkto planu.

Dabar: visas regresijų rinkinys ir naujas HTTP CSV scenarijus; tik po to sąlyginis matavimas / API rotation (tarpinis matavimas 4849, dar ne galutinis). Toliau native browser, serverių patikra → **atskira verified backup komanda** → tik patikrinus rezultatą migration, stulpelių / eilučių kontrolinės sumos; final docs / build/test/metrics.


## 2026-12-14 — licencijų valdymo papildymas (aktyvus)

Pradinis Git švarus, HEAD ae2ee11, SDK 10.0.401. Prieš pakeitimus Web build 0/0, **135/135**, Roslyn **4053 used / 3178 be brace-only**. Aktyvus pavedimas: stale review Revision → renewal offers / payment / history / reports → CSV preview / atomic grant → lifecycle / reminders → matavimas ir tik jei dar reikia API key rotation → verified backup / additive migrations → visas testas / browser / dokumentai. Jokių commit/push/merge. Esamos DB / ZIP neliečiamos iki patikrintos priešmigracinės kopijos; backup ir EF atskiros komandos, failure stabdo procesą.

Dabar: stale moderation formose privalomas Revision ir tikrinimas prieš sprendimą, išlaikant DB concurrency token. Regresija tikruose atskiruose HTTP request tiek approve, tiek reject; testai vykdomi. Schema kol kas nekeista.


## C blokas — funkcinė apimtis užbaigta, apimties / backup ribos nurodytos

2026-12-08 (Europe/Vilnius). Pradinis Git švarus, HEAD b9ce6fb, SDK 10.0.401. Naudotojo naujas pavedimas autorizavo C po mažos currency pataisos. **Currency select tik commerce, automatinis CSRF POST pasirinkus USD, Home nėra. English UI išliko.** A/B purchase, Library Download ZIP, upload → draft → publish ir visos ankstesnės apsaugos išsaugotos. Commit / push / merge nedaryti.

**Įgyvendinta:** owner API keys (hash / once / scopes / expiry / last-used / revoke / search / status), atskira ApiKey schema ir Integration API su rate / ProblemDetails / owner ir ISO minor-unit money; Admin dashboard / UTC filtered integer SQLite per-currency reports / CSV; aiškus Development idempotentinis demo CLI su realiais private ZIP; sąlyginis pilnas bundle modulis (2–20 komponentų / atskiros kainos / vardiniai selectors / auditas / overlap / centai / istorija / viena licencija kiekvienam / atominis payment). Navigation / mobile / keyboard integruoti į tą patį dizainą. README, DEMO, FINAL_REPORT, D025–D029, planai ir actual inventory atnaujinti.

**Atlikta:** Web build **0 errors / warnings**, visas Tests **135/135**, 0 skipped (124 pradinių + 11 naujų); po paskutinės tik empty-state tekstinės pataisos build 0 / 0 ir API **3/3**. SQLite owner / CSRF / API cookie-only / scopes / blocked / expiry / revoke / 429 / foreign validate / money; žinomos per-currency report sumos / empty / UTC boundary / CSV formula; demo idempotence / ZIP hashes; bundles tikslūs centai / coupon / immutable kopijos / licenses / payment replay / overlap / missing currency / changed review / tikras DB trigger rollback. Ankstesnės pay/pay, pay/cancel, coupon/reset/quota konkurencijos / replay / missing ZIP regresijos praėjo. Pending model changes nėra. git diff --check be klaidų.

**Tikra Edge:** `BLOCK_C_BROWSER_OK`: currency Home hidden / auto-select / missing GBP, EUR 93.60 / USD 120.00 pirkimai, cart count / coupon, review / du Admin unread, Library realaus ZIP SHA-256 / limit / request / approve / notification / naujas ZIP, bundle 10.01 → 9.01 EUR / komponentų licenses, API once / header-only / revoke, report 102.61 EUR / 120.00 USD / Admin CSV, 1440×1000 ir 390×844 / keyboard / no overflow / no JS errors. Artefaktai `C:\Users\povil\AppData\Local\Temp\CreatorVault-block-c-browser-d0351eff64a545bebdf5c120b6eca3df`. Paskutiniai key name/status filters atskirai Edge mobile / Enter **FINAL_API_FILTER_UI_OK**, `C:\Users\povil\AppData\Local\Temp\CreatorVault-c-final-ui-d5c6a3dec0a249eca66f57fbe0630135`; screenshots peržiūrėti. CLI izoliuotoje TEMP DB: created → unchanged, verified backup tool OK. Visi savo serveriai sustabdyti.

**Reali apimtis:** runtime **118** įrašų = 52 GET / 62 POST / 1 HEAD / 3 Home ANY; palyginimas **92/92 funkcijos**, 4 išsaugotų MVC route atitikmenys, o ne 92 identiški literal path. 26 papildomi įrašai atskirai JSON. Roslyn konservatyvus aktyvus Core/Web **4053 code / 3178 be brace-only**, DTO/form dalis jau viduje; **5001 kriterijus nepasiektas**. Išimtos migrations / tests / tools / console / Identity adapters / template / žinomas legacy compatibility. Metodika / failų ir modulių skaičiai FINAL_REPORT / code-metrics.json, nenaudojamas kodas nepridėtas.

**Svarbus procedūros incidentas:** dvi naujos AddApiKeys / AddDemoAndBundles migracijos vietinei DB pritaikytos **be naujos verified prieš-C kopijos**, nes backup komanda dėl dvigubo Web kelio nepavyko, o EF kita komanda vis tiek startavo. Mano klaida naudotojui pranešta darbo metu. Migracijos tik additive CREATE / nullable ADD COLUMN, senų business rows UPDATE / DELETE nėra, seni migration / ZIP neliesti. Iškart **po** migravimo padaryta verified `%TEMP%\LicenseManager.Practice-backups\after-block-c-20261208T195054Z.db`: 33 lentelių source/copy hash sutampa, integrity/FK OK. Tai nėra before kopija ar before/after visų senų eilučių įrodymas. Nei down / restore, nei duomenų perrašymo nedaryta. tools/backup-database.py atskiras, pats EF nekviečia; jo veikimas patikrintas demo. Išsamiai FINAL_REPORT.

**Neatlikta / ribos:** 5001 LOC nepasiekta; prieš-C backup procedūros nesėkmė. Production / proxy / multi-instance / load / tikros naudotojo paskyros nebandytos. Vieno proceso limiter, precision 2, simulated payment ir transfer starts ribos išlieka. Siūlomi, ne atlikti naudotojo browser žingsniai — FINAL_REPORT / DEMO. **Aktyvus vykdymas baigtas; kitas žingsnis naudotojo peržiūra / jo commit pasirinkimas. Naujo bloko ar papildomos LOC apimties savarankiškai nepradėti.**

## Ankstesnė vykdymo istorija (ne aktyvūs nurodymai)


## C blokas — aktyvus

2026-12-08 tarpinė būsena: currency / API / reports / demo / bundles įgyvendinti. Visas rinkinys buvo **134/134**; po bundle rollback / API 404 / UTC pataisų tiksliniai **9/9**. Native Edge vykdomas; pirmas paleidimas sustojo dėl testinio helper klaidingo lūkesčio: GBP switch su trūkstama produkto kaina teisingai atmetamas, helper nepagrįstai tikėjosi GBP. Helper taisomas, tai ne programos regresija. Build 0 klaidų / įspėjimų. Runtime **118 įrašų**, automatinis semantinis palyginimas **92/92 planuotų funkcijų**, 4 išsaugoti legacy MVC route mapping, ne tapatūs literal URLs. Roslyn po bundles: **4079 code / 3194 be brace-only** (5001 riba nepasiekta; galutinį matavimą atnaujinti).

**Duomenų išsaugojimo procedūros klaida (nenutylėti):** prieš C migracijas serverio nebuvimas patikrintas. Backup Python komanda nepavyko, nes workdir Web ir source kelias turėjo dar vieną Web segmentą; shell vis tiek paleido sekančią EF komandą. Naujos **20261208193720_AddApiKeys** ir **20261208194634_AddDemoAndBundles** jau pritaikytos vietinei DB be naujos patikrintos prieš-C kopijos. SQL tik CREATE TABLE / CREATE INDEX / nullable ADD COLUMN, ne UPDATE / DELETE senoms verslo lentelėms. Senos migracijos neperrašytos, private ZIP nejudinti. **Po migravimo** verified SQLite backup API kopija `%TEMP%\LicenseManager.Practice-backups\after-block-c-20261208T195054Z.db`, 33 verslo lentelės, visos source / copy eilučių ir stulpelių SHA-256 sutampa, integrity_check ir foreign_key_check sėkmingi. Negalima teigti, kad kopija padaryta prieš migraciją ar kad turime būtent prieš-C visų dabartinių duomenų hash. Ankstesnė prieš-UX kopija yra istorinis atkūrimo taškas, ne šio pavedimo before kopija. Naudotojas informuotas commentary. Toliau jokio down / restore / duomenų perrašymo; pateikti šį procedūros ribotumą galutinėje ataskaitoje.

Kitas: baigti native Edge scenarijų / sutvarkyti UI rastas klaidas, README / DEMO / FINAL_REPORT, galutinis build + visas testas + model changes + endpoint / LOC eksportai.

Tarpinė patikra: Web build 0 klaidų / įspėjimų; currency + API + reports + inventory **17/17**. API keys / scopes / owner / cookie-only 401 / 403 / expiry / revoke / 429 ir SQLite EUR / USD agregacijos su ribinėmis UTC datomis patikrintos. API keys migracija sukurta, vietinei DB dar netaikyta. Demo seed įgyvendinamas; pirmas jo testas aptiko trūkstamą modelio registraciją (taisoma, sėkmingu nelaikoma). Pradinis HEAD b9ce6fb. Susijęs serveris PID 23608 sustabdytas prieš build. Currency testas praėjo; senos decimal Range ribos pataisytos invariant culture.

Matavimas Roslyn tools/Measure: šiuo tarpiniu tašku 3868 C# code lines (3020 be brace-only), todėl po C pagrindo ir spragų patikros reikalingas autorizuotas produkto rinkinių modulis. Tai tikras checkout / snapshot / centų / licencijų scenarijus, ne LOC papildymas formatavimu.

2026-12-08. Naudotojas pavedė pirmiausia pataisyti currency valdiklio vietą / USD pasirinkimą, tada visą C (14–17), visą UI išlaikyti English. Pradinis Git medis švarus, SDK 10.0.401. Aktyvu: currency valdiklis tik commerce puslapiuose, automatinis CSRF POST pasirinkus; patikra prieš C. Toliau: API keys / API → per-currency reports → Development demo / UI → matavimo tools / spragos / prireikus bundles → verified backup / migracijos → galutinė regresija / docs. Esami A/B duomenys / ZIP / saugumo taisyklės išsaugomi. Commit / push / merge nedaryti.


## UX ir kelių valiutų kainodara prieš C — užbaigta

2026-12-08 (Europe/Vilnius). Pradinis Git medis švarus, HEAD df210bd, SDK 10.0.401. Visas papildomas UX / valiutų pavedimas įgyvendintas, išlaikant A / B, anglų UI ir privatų Library ZIP. C nepradėtas; commit / push / merge neatlikti.

**Užbaigta:** atskiro Admin seen žymekliai / versijos, Support pokalbių ir Pending reviews badge / unread stilius / detail CSRF ack, nauja veikla po seen; reset su žmogui suprantamu produktu / licencija / usage, Pending / Approved / Declined atskirai nuo Conversation status, atskiromis vidine / vieša priežastimis, vienkartiniu atominiu reset ir vienu produkto outcome notification; cart ikona / DB count / shared totals / inline coupon error / Clear; checkout su peržiūros token ir pakartotiniu kainos / currency / plano patvirtinimu, Create unpaid order → Complete simulated payment; grouped coupon form, named scope / selector / ribota paieška, timezone / DST / bounds, No expiry / Unlimited / preview / įvesties išlaikymas; produktų / grant / licencijų / istorijos selectors, planų No expiry; sisteminiai English fallback. Tikros atskiros EUR / USD / GBP kainos, missing ≠ free, vienas cart / order currency, coupon Currency / MinimumCurrency, istorinės kopijos. Nėra FX ar EUR kopijavimo. Išsamūs failai ir scenarijai STATUS, sprendimai D022–D024.

**Atlikta:** galutinis įprastas Web build 0 klaidų / įspėjimų; visas rinkinys **124/124**, 0 skipped (114 išlaikyti + 10 naujų StorefrontUx atvejų). Per-Admin read / naujas activity / stale ack / CSRF; shared cart count / sums / coupons; fixed / minimum currency; missing / free price / naujas tik USD produktas; UTC schedule; istorija / migracija; changed price / changed currency / kito savininko arba praleistas review token; reset paaiškinimo privatumas. Visos ankstesnės pirkimo / pay-pay / pay-cancel / kupono paskutinio use / reset concurrency / owner / atomic quota / ticket replay / ZIP regresijos išlaikytos. Testų duomenys tik laikini.

**Tikra Edge:** galutinis pilnas EUR / USD pirkimų scenarijus, 93.60 EUR ir 120.00 USD cart = checkout = order; originalus EUR nepakinta; GBP switch atmetamas dėl konkretaus produkto; cart ikona / count / apply-remove coupon; vardų selectors; du atskiri Admin / review badge / individualus ack / moderation, customer reset / du replies = vienas unread pokalbis / approval / private audit reason / produkto notification / tikras ZIP SHA-256. Desktop 1440x1000, mobile 390x844, Tab / Enter realus currency submit, be overflow / JS klaidų, nuotraukos peržiūrėtos. Laikini scenarijai / nuotraukos `%TEMP%\CreatorVault-currency-browser-7dd36ad530c641dfaa800b0b005acc64`. Visi savo serveriai sustabdyti. Paskutinės tekstų / inline error ir EUR suderinamumo delegato pataisos padengtos galutiniu build / 124 testais; native scenarijus bendrą UI patikrino prieš šiuos ne verslo taisyklių pakeitimus.

**Schema / kopija:** susijusio Web serverio nerasta (CIM read-only patikrai po sandbox Access denied naudotas oficialus leidimas). SQLite backup API verified kopija `%TEMP%\LicenseManager.Practice-backups\before-ux-currency-20261207T235720Z.db`. Pritaikyta 20261207234417_AddCurrencyAndAdminActivity: tik naujos lentelės / stulpeliai / customer activity backfill, senoms kainoms / orders / coupon / cart EUR. Po migravimo visų 25 ankstesnių lentelių senų stulpelių / eilučių kontrolinės sumos sutampa, integrity_check / foreign_key_check sėkmingi. Senos migracijos / ZIP / DataProtection raktai neliesti. Pending model changes nėra. actual-endpoints eksportuotas iš runtime, **98 MVC įrašai** (+6), Home / HEAD įskaitomi atskirai nuo funkcijų. Git diff --check klaidų nėra.

**Ribos / neatlikta:** jūsų asmeninės paskyros / production / proxy / multi-instance nebandyti. Dabartinis valiutų kontraktas precision=2; papildomos konfigūruojamos valiutos turi turėti du minor-unit skaitmenis. USD / GBP kainas vietiniams produktams suveda Admin, jos automatiškai nekopijuotos. Istorinė DecisionReason lieka privati, jei DecisionMessage nėra, klientas mato saugų bendrą tekstą. Be JS ack yra rankinis POST, preview ir conditional rodymas riboti. Mokėjimas imituotas, kvota skaičiuoja perdavimo pradžias. STATUS pateikia tikslius siūlomus naršyklės žingsnius. AGENTS / abu planai atnaujinti C valiutų grupavimui / DTO, C funkcijų nekūrėme.

**Aktyvus žingsnis:** nėra. **Kitas žingsnis:** naudotojo rankinė peržiūra ir jo pasirinktas commit; C tik atskiru pavedimu. Žemiau — ankstesnė istorija, ne aktyvūs nurodymai.

## B blokas (promptai 8–13) — užbaigtas

2026-12-08 (Europe/Vilnius). Pradinis Git medis švarus, HEAD 8e1b64b, SDK 10.0.401. Naudotojo patikrinti A ir angliškos UI pakeitimai išsaugoti. B etapai vykdyti nuosekliai be tarpinių leidimų; C nepradėtas, commit / push / merge neatlikti.

**Užbaigta:** DB krepšelis / PricingService / centai / užsakymo kainų, pavadinimų ir plano taisyklių kopijos / idempotentinis checkout; procentiniai ir fiksuoti kuponai su visais filtrais ir atominėmis ribomis; Admin klientų paieška / detalės / blokavimas / rolės ir esamų sesijų patikra; Support pokalbiai / būsenos / vienkartinis DownloadReset; transakciniai DB pranešimai / unread / savininko read; tikrų pirkėjų atsiliepimai / edit / soft delete / moderavimas / vieši vidurkiai. Visi moduliai pasiekiami per anglų CreatorVault UI; tiesioginis My Library Download ZIP ir Draft → Publish išsaugoti. Krepšelio mokėjimas pašalina tik užfiksuotų įrašų ID, o ištuštėjusiam krepšeliui pašalina tą patį kuponą; vėliau įdėti produktai / kitas kuponas ir payment replay jų nekeičia.

**Patikros:** įprastas Web build 0 klaidų / įspėjimų; visas rinkinys 114/114 (88 išsaugoti + 26 nauji), 0 skipped. Po paskutinės kupono išvalymo taisyklės pataisos visas rinkinys vėl 114/114, build 0 klaidų / įspėjimų. Tikros laikinos SQLite / privačios saugyklos / netikros paskyros. Checkout / coupon last use / Admin role / support reset / download kvotos ir bilieto konkurencija, rollback ir svetimi ID / CSRF patikrinti. Ekrano formų URL ir Admin klientų query klaidos, aptiktos Edge, sutvarkytos su HTTP regresijomis. Model pending changes nėra; git diff --check klaidų nėra. Runtime MVC inventorius 92 (B +40, įskaitant Home / HEAD; ne visų 92 planuotų punktų pažadas).

**Naršyklė:** galutinis check.mjs išvedė BLOCK_B_BROWSER_OK: du produktai / 20% / 83.20 EUR, dvi licencijos, Library ZIP SHA-256, limitas / istorija, support reply / approve reset / kitas ZIP, notifications / read, review moderation, esamos sesijos block / unblock, savininkas, desktop / mobile / keyboard. Mobilus Account Enter → ArrowDown → Enter atidaro Notifications po pilno meniu išsiskleidimo. JS klaidų nėra, 390 px nauji puslapiai neperpildo, nuotraukos peržiūrėtos. Scenarijai ir nuotraukos `%TEMP%\CreatorVault-block-b-browser-3d14f1ebcb89483cac67dcf49f07f5e2`. Visi testiniai serveriai sustabdyti.

**Schema / duomenys:** penkios naujos AddCartAndMoneySnapshots, AddCoupons, AddSupport, AddNotifications, AddReviews migracijos pritaikytos vietinei DB po nuoseklios SQLite backup API kopijos `%TEMP%\LicenseManager.Practice-backups\before-block-b-20261207T225223Z.db`. Prieš taikymą susijusio Web serverio nebuvo; naudotojo procesų stabdyti neprireikė. Integrity / FK kopijoje ir po migravimo sėkmingi; visų 17 ankstesnių lentelių senų stulpelių / eilučių kontrolinės sumos sutampa (kainos palygintos centais). Model pending changes nėra. Senos migracijos / įkelti ZIP / DataProtection raktai neliesti. Tik nauja netaikyta Notifications migracija buvo perkurta taisant jos pavadinimą, kaip užfiksuota tarpiniame žurnale.

**Ribos:** jūsų asmeninės paskyros automatikoje nenaudotos; production / proxy / multi-instance nebandyti. Mokėjimas imituotas, kvota skaičiuoja perdavimo pradžias. Ankstesni pavadinimai negali būti atkurti istoriškai, kai A jų nekopijavo; backfill naudoja migracijos metu esamą pavadinimą, ateities užsakymai saugo kopijas. C API / raktai / reports / demo seed nepradėti. Išsamūs failai, komandos, matavimas ir rankinė naršyklės patikra — [STATUS](STATUS.md).

**Aktyvus žingsnis:** nėra; B įgyvendinimas ir patikros užbaigti. **Kitas žingsnis:** naudotojo rankinė B peržiūra / jo pasirinktas commit. C nepradėti be atskiro pavedimo. Toliau pateikiami ankstesni įrašai yra istorija, ne dabartinės užduoties aktyvūs nurodymai.

## UI ir My Library atnaujinimas prieš B bloką — užbaigtas

2026-12-07 (Europe/Vilnius). Visi ankstesni A pakeitimai jau buvo darbo medyje ir išsaugoti. Naudotojo patvirtinimas: ankstesnį trūkstamą mygtuką lėmė nepaskelbtas ZIP. Upload → Draft → Publish išlaikyta be automatinio publikavimo. Blokas B nepradėtas; commit / push / merge neatlikti.

**Užbaigta:** angliška klientų / Admin / Identity UI, en-GB formatas ir UTC žymos, glaustesni puslapiai ir kompaktiniai filtrai, Store / My Library / Orders bei Account meniu, grupuota aktyvi Admin navigacija. My Library turi tiesioginį apsaugotą POST Download ZIP į naujausią Published pagal esamą Id DESC tvarką, būseną / likutį / trumpą negalimumo priežastį, License details / Order details / View versions. Bendra LibraryService / DownloadEligibility logika naudojama bibliotekoje ir detalėse; bilietai, savininkas, CSRF, atominė kvota bei perdavimo pradžių semantika išsaugoti. Neprivalomų tuščių release notes / produkto aprašo laukų ViewModel validacija sutvarkyta, EF modelis nekeistas.

**Atliktos patikros:** izoliuotas Web build — 0 klaidų / įspėjimų; visas rinkinys — 88/88, 0 praleistų. Naujos SQLite / HTTP bibliotekos regresijos tikrina latest Published baitus, draft / archived atmetimą, peržiūrą be kvotos, suspend / expiry / limitą, audituotą reset, savininką / Admin be išimties ir CSRF. Senos pirkimo / mokėjimo pakartojimo, ticket replay / lygiagretumo / rollback regresijos išlaikytos. HasPendingModelChanges() = false. actual-endpoints.csv eksportuotas iš runtime, 52 įrašai, maršrutai išlaikyti.

**Naršyklė:** tikra headless Edge 1440x1000 ir 390x844, laikinos SQLite / privačios saugyklos ir netikros paskyros. Patikrinta draft → sąmoningas publish eiga, pirkimas, tiesioginis naujausias ZIP iš Library su SHA-256 sutapimu, limito istorija, Admin reset / kitas perdavimas, filtrai / tuščia būsena, Account settings, savininko 404, aktyvios Admin sekcijos ir mobilus meniu. Tab su matomu fokusu → Enter atsisiunčia tinkamą ZIP. JS klaidų nenustatyta. Visi šios užduoties testiniai serveriai sustabdyti.

**Pakeistos schemos:** nėra. Esama vietinė DB, įkelti ZIP ir naudotojų turinys neliesti; naujų migracijų nepridėta. Ankstesnės A migracijos žemiau — istorija.

**Aplinka / likusi rankinė patikra:** įprastą bin užrakino naudotojo jau veikiantis Web procesas (MSB3027/MSB3021); jis nestabdytas. Patikros atliktos atskirame `%TEMP%\CreatorVault-ui-artifacts-1d1712484c2042ae845e39dac52ef801`, izoliuotam restore suteiktas oficialus tinklo leidimas. Naršyklės scenarijai / nuotraukos: `%TEMP%\CreatorVault-ui-browser-35c41d110fef4412acbbf472bcacdbe8`. Su naudotojo asmeninėmis paskyromis ir esamu ZIP automatika nedirbo. Konkrečios komandos ir rankiniai žingsniai — [STATUS](STATUS.md).

**Aktyvus žingsnis:** nėra. **Kitas žingsnis:** naudotojo serverio perkrovimas ir rankinė peržiūra, tada jo pasirinktas commit. Bloko B nepradėti be atskiro pavedimo.

Toliau — ankstesnio A bloko tęstinumo istorija.

2026-12-07 (Europe/Vilnius). **BLOKAS A UŽBAIGTAS.** Nėra aktyvaus programavimo ar testinio serverio. Commit / push / merge / publikavimas neatlikti. Tikroji galutinė būsena ir rankiniai žingsniai: [STATUS](STATUS.md).

## Pradinė būsena

Pradinis git status: tik naudotojo `?? docs/CODEX_3_UZDUOTYS.md`, jo nekeista. .NET SDK 10.0.401. Promptas 1 jau buvo sekamas Git ir naudotojo patikrintas. Perskaityti AGENTS, planas, planuojami ir faktiniai endpointai, STATUS, DECISIONS, BASELINE. A bloko etapų taisyklė įrašyta į AGENTS, kitos taisyklės išsaugotos.

## Užbaigti etapai ir jų patikros

1. **UI (promptas 2):** CreatorVault Layout, Admin layout, CSS kintamieji, fokusas, mobilus meniu, pavojingų veiksmų patvirtinimai. Build be klaidų / įspėjimų, 58/58 testai su nauju tikru Identity logout.
2. **Auditas (3):** AuditEntry / AuditService, Admin filtrai ir puslapiavimas, produkto kūrimas ir CLI Admin suteikimas toje pačioje transakcijoje su auditu. Build sėkmingas, 60/60 testai, įskaitant rollback ir teises.
3. **Katalogas (4):** kategorijos, metadata, saugūs SVG viršeliai, paieška / filtrai / rikiavimas / puslapiavimas, detalės, Admin create/edit/archive/restore. Build sėkmingas, 62 funkciniai testai ir papildomas endpointų apsaugos testas. Inventorius eksportuojamas iš MVC runtime metadata.
4. **ZIP ir versijos (5):** privati saugykla, srautas / limitas / signatūra / SHA-256, laikinas failas + pervadinimas ir kompensacija; Admin upload/edit/publish/archive, vieša istorija. Build sėkmingas, 66/66 testai; atskiri ReleaseTests po deterministinio ZIP datos pataisos 3/3.
5. **Licencijos (6):** planų taisyklių kopija, TimeProvider expiry, Admin suspend/activate/reset/limit/expiry/bulk/grant su auditu ir AdminGrant užsakymu. Build sėkmingas, 69/69 testai.
6. **Atsisiuntimas (7):** hash saugomas savininko bilietas, 60 s, SQL sąlyginė kvota / sunaudojimas / istorija vienoje transakcijoje, atidarytas srautas prieš nurašymą, no-store / range off / HEAD 405, kliento ir Admin istorija. Build sėkmingas, 79/79 testai su dviem DbContext ir tikru HTTP ZIP.
7. **Bendras auditas:** trys tikri LT Identity puslapiai, papildomos zero-limit / svetimos versijos / registracijos regresijos. **81/81 galutiniai testai**, Web build 0 klaidų / įspėjimų. Galutinis mobiliojo audito teksto laužymo CSS pataisos build taip pat sėkmingas; vėliau C# nekeistas.

STATUS ir actual-endpoints atnaujinti po vidinių etapų. Visi nauji moduliai sujungti su UI. Po šešto etapo darbas tęstas iki bendros patikros ir migracijų užbaigimo.

## Galutinės atliktos patikros

- Headless Edge + laikinas playwright-core: Admin upload/publish, limitas 1, kliento login ir pirkimas, tikras ZIP su sutampančiu SHA-256, limitas ir jo istorija, audituotas reset ir antras ZIP, kito kliento 404. Darbalaukis 1440x1000 ir mobilus 390x844, mobilus meniu / biblioteka, puslapio JS klaidų nėra.
- Klaviatūros Tab: skip-link į turinį ir matomas fokusas. Admin Products / Audit / Plans / Licenses / Downloads po pataisos telpa 390 px pločio lange (scrollWidth=390).
- Pirmas vizualinis bandymas be statinių failų Testing hoste neįskaitytas. Tik testų hoste pridėtas UseStaticWebAssets, po to tikrintas CSS fonas ir realus vaizdas. Rastas audito SHA-256 teksto perpildymas pataisytas overflow-wrap; pakartotinė naršyklės patikra sėkminga.
- Nuotraukos, scenarijai ir demo.zip: `%TEMP%\CreatorVault-browser-e30cd8272c2f41a08839d87314f24ff3`. Tik netikros paskyros / raktai. Visos laikinos DB ir privačios testų saugyklos naudojamos atskirai nuo vietinės DB; serveriai sustabdyti.
- Įprastas Kestrel su migruota vietine DB ir esama konfigūracija: katalogas, CSS / Bootstrap / JS / SVG, Login / Register 200; anoniminiai Admin / biblioteka / istorija 302 į prisijungimą. Tik GET, duomenys nekeisti.
- Runtime MVC inventorius: 52 įrašai; Identity / static / aliases atskirai ir neskaičiuojami kaip MVC verslo veiksmai.
- Roslyn matavimas: Core+Web be migracijų 2487 fizinės / 2137 kodo eilutės be komentarų; atmetus vien skliaustų / kabliataškių eilutes 1624. Tests 1409/1232; migrations+snapshot 6450/4982; console 128/109. 5000+ nepasiektas, naujo kodo kiekiui nedauginta.

## Pakeistos schemos ir vietinė DB

Naujos migracijos: AddAudit (20261207191514), ExpandCatalog (20261207192117), AddProductReleases (20261207192647), AddLicenseManagement (20261207193420), AddControlledDownloads (20261207194111). Senos migracijos neperrašytos.

Prieš taikymą SQLite backup API sukurta nuosekli kopija `%TEMP%\LicenseManager.Practice-backups\before-block-a-20261207T195357Z.db`; integrity ir FK patikros sėkmingos. Visos penkios migracijos pritaikytos. Ankstesnių programos lentelių senų stulpelių / įrašų palyginimas su kopija sutapo, integrity_check ir foreign_key_check sėkmingi. Senų licencijų expiry=null; raktai / aktyvumas / limitai / skaitikliai išsaugoti. EF model pending changes nėra.

Pirmas agento smėliadėžės update sustojo dėl EventLog prieigos po AddAudit, prieš ExpandCatalog SQL vykdymą. Oficialiu leidimo mechanizmu update pakartotas įprasto naudotojo teisėmis ir užbaigtas. SQLite lentelių perstatymo PRAGMA įspėjimai neišjungti; galutinis duomenų palyginimas patvirtino išsaugojimą.

## Neatlikta / ribos / kitas veiksmas

Neatlikta naudotojo asmeninė patikra su jo vietinėmis paskyromis, produkcinis hostingas / proxy, antivirusinis skenavimas ar tikri pinigai. Vietiniams produktams tikri ZIP nebuvo automatiškai sukurti: Admin įkelia / paskelbia savo bandomą failą.

Filesystem ir DB neturi bendros ACID; proceso nutrūkimas gali palikti failą be DB įrašo. Nutrauktas jau pradėtas perdavimas kvotos automatiškai negrąžina. Ilgai užrakinta DB gali neleisti įrašyti net Busy istorijos; tada saugus įspėjimas be raktų. Bilietų / istorijos automatinio valymo ir savitarnos pagalbos modulių nepridėta.

Kitas veiksmas: naudotojo peržiūra ir naršyklės žingsniai STATUS, tada naudotojo commit. Kito bloko nepradėti be atskiros užduoties.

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
