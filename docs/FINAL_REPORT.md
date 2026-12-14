# Product-media Revision pataisa

## 2026-12-14 — product-media Revision duomenų pataisa

Patvirtinta priežastis: AddPublicMediaAndExchangePricing pridėjo MediaRevision su tuščiu default ir tik seed1–3 backfill; development produktai4–7 liko tušti,7length0. GET/Razor teisingai perduodavo tikrą tuščią DB reikšmę, todėl MVC Required atmesdavo POST. Nauji Product jau turi nonempty initializer "initial"; tai atskirai patikrinta realiu Admin create service / media GET.

Nauja **20261214141738_BackfillProductMediaRevisions** – tik SQL data repair, be schema rebuild: null/empty/all .NET whitespace → random32hex token, valid/padded nonempty token nekeičiami. Down negrąžina netinkamų reikšmių. Sena taikyta migracija, Product model initializer ir concurrency token neperrašyti. MediaForm.Revision Required padaryta explicit; jokių GET/POST automatinio token keitimo fallback. Stale POST išlaiko submitted token ir reikalauja refresh.

Build0 errors/warnings; focused MediaRevisionMigrationTests + PublicMediaTests **15/15**, visas rinkinys **195/195**,0skipped (+3). Naujas testas kuria7pre-media schema, įrodo originalų blank, taiko fix ir atveria tikrą Identity Admin MVC page, iš hidden form skaito revision, multipart cover PNG ir gallery GIF upload sėkmingi; stale/missing revisions atmetami, stale hidden token nekeičiamas, failų/rows nedaugėja. Nullable SQLite testas tikrina actual migration SQL su null ir visais .NET whitespace; valid byte-for-byte tokens ir pakartotas update0changes. Naujo produkto tikra forma rodo persisted nonempty token. Testai tik TEMP DB/storage ir esami fixtures.

Development serveris sustabdytas (17804/3008); atskira backup komanda exit0 **%TEMP%/LicenseManager.Practice-backups/verified-20261214T141725070225Z.db**, integrity/FK/all-table signatures OK. Dar kartą sulyginta DB prieš taikymą. Migracija pritaikyta; po jos pasikeitė tik4–7invalid MediaRevision, visi kiti duomenys45business lentelėse ir visi valid tokens sutampa su backup. Product media/ZIP failai neliesti. Pending model changes nėra. Po patikros atstatytas originalus HTTPS serveris https://localhost:7001 / http://localhost:5232; jo įprastas FX worker po paleidimo atnaujino rate cache/audit. Jokių užklausų su development cover/GIF upload testavimui nedaryta.

Rankinė patikra: https://localhost:7001/admin/products/7/media → Ctrl+F5 → Media purpose Cover image +PNG/JPEG/WebP,title/alt → Save media; tada Product preview gallery +GIF,title/alt → Save media. Abu sėkmingi. Dviejuose tabuose atverti tą patį puslapį, A išsaugoti, B pateikti seną formą: "Product media changed. Refresh and review it again."; refreshB leidžia pateikti naują versiją. Prieš pataisą atvertą blank-token tab būtina perkrauti. Commit/push neatlikti; ankstesni currency/CSS ir dokumentų pakeitimai išsaugoti.

---

# Naujausias mažas pataisymas: Automatic EUR ir rodyklė

## 2026-12-14 — Automatic EUR Lietuvoje ir pasirinkiklio rodyklė

Pataisytas en-GB naršyklės Lietuvoje scenarijus: Automatic pirmiau naudoja naršyklės regioninės IANA laiko juostos užuominą (Europe/Vilnius → EUR), po to ankstesnį locale fallback. Svetainės kalba lieka English. Rankinis pasirinkimas ir populated cart currency neperrašomi. Užuomina siunčiama į esamą CSRF POST /currency su detectOnly, išsaugoma HttpOnly cookie; jokio geolocation / išorinio IP serviso ar DB schemos pakeitimo. Pasirinkiklis turi atskirą vietą rodyklei ir pakankamą min-width.

Build 0 errors/warnings; visas rinkinys **192/192**, 0 skipped (+8). Native Edge **CURRENCY_REGION_ARROW_OK**: en-GB + Europe/Vilnius, logged-in cart0, rankinis GBP/Automatic EUR, London/New York, nėra reload loop / JS errors, tekstas/rodyklė/focus telpa1440/1024/768/390px. Screenshots peržiūrėti; laikinas serveris sustabdytas. User veikiantis serveris nestabdytas, build/test output naudoti TEMP; kad C# pakeitimai įsigaliotų, jį reikia perpaleisti. Esama DB/private files neliesti. Roslyn **5485 /4325**,124files; endpointai tie patys152. Commit/push/merge neatlikti.

Ankstesnio pilno pavedimo ataskaita toliau yra jo užbaigimo istorija.

---

# CreatorVault UX, medijos ir valiutų atnaujinimas

2026-12-14 (Europe/Vilnius). Pradinis Git švarus, HEAD `4ee3834`, SDK 10.0.401. AGENTS.md ir ankstesni planavimo failai pašalinti; jų neatkūriau. Šis skyrius yra dabartinė būsena ir pakeičia senus matomo simulation/demo teksto, cover valdymo bei „No currency conversion“ apribojimus. Techninis mokėjimas tebėra vietinis imitavimo mechanizmas, be realaus mokėjimo tiekėjo ar kortelių.

## Įgyvendinti reikalavimai

1. **Terminai ir UI tekstas.** Downloads / Download attempts / Downloads used / Additional downloads / Remaining downloads; rezultatas „Download started“. Vidinis TransferStarted, DB/API identifikatoriai ir istorinis auditas nepervadinti. Skaitiklio `details/summary` informacija pasiekiama klaviatūra ir lietimu: „Each started download uses one attempt, even if you cancel it before it finishes.“ Pašalinti nuolatiniai transfer-start ir akademinio demo / simulated-payment paaiškinimai iš renderinamo UI. Place order → Unpaid → Confirm purchase → Confirmed; nepateikiamas teiginys apie tikrą kortelės nuskaičiavimą. Privacy išsaugo account/order/license/download/IP aprašymą. Report HTML/CSV skiria Product purchases / License renewals ir ISO valiutas.
2. **Formos ir pasirinkikliai.** Visi vieno produkto Admin pasirinkimai (Reports, Coupons, Grant, Licenses, Lifecycle) naudoja vieną paieškos valdiklį su native select fallback. Bounded Admin-only paieška, pasirinkto produkto išlaikymas už pirmų 100, loading / no-results / failure, Enter / arrows / Escape / focus, optional All products. Teksto rašymas nesirenka ir neteikia report formos. Product type, optional Software compatibility ir Additional requirements; nėra naujo produkto After Effects numatymo. Saugomi ankstesni įvesti duomenys. Vienos licencijos limito forma aiškiai nurodo savo apimtį; atskiras testas įrodo, kad planas ir kito kliento licencija nesikeičia. Filtrai persikelia į eilutes; Status telpa ir ties 390 px.
3. **Viršelis ir galerija.** `/admin/products/{productId}/media`: tikras cover upload / draft / publish / replace / remove / default fallback; bendras product edit nerašo CoverPath. Gallery iki 10 su title/caption/alt, metadata edit, replacement/removal, Move up/down, upload progress ir vietine peržiūra. JPEG/PNG/WebP ≤10 MB, GIF ≤20 MB, MP4/WebM ≤100 MB. Produktų Store/details/Library naudoja tą patį viršelį ir proporcingą 16:10 konteinerį. Public Product preview turi tabs/thumbnails, video controls / playsinline / preload none / lazy active source, range seeking ir statinį GIF poster iki aiškaus Play. Reduced motion neįjungia GIF automatiškai; galerijos nėra, jei nėra paskelbtų elementų.
4. **Medijos sauga ir nuoseklumas.** `ProductMedia`, `Product.MediaRevision` concurrency token, `ProductMediaService`, `PublicMediaStorage` ir kontroliuojami MediaController endpointai. Failai pagal nutylėjimą `%LOCALAPPDATA%/CreatorVault/PublicMedia`, už šaltinio katalogo ir atskirai nuo PrivateStorage. Serverio GUID vardai; failo parašo / SkiaSharp decoder / TagLibSharp container patikra, ne MIME ar pradinio vardo pasitikėjimas. Still images kanonizuojamos WebP; GIF kadrai tikrinami ir sukuriamas statinis poster. Iki 8192 px kraštinė / 24 MP, iki 300 GIF kadrų / 300M bendrų frame pixels, dvi vienalaikės image decode operacijos. MP4 struktūros / metadata ir WebM DocType / parser patikra; dideli video neįkeliami į atmintį. Video su žinoma trukme ≤2 val.; valid WebM be duration metadata priimamas. Generic video poster, be transcoding. Draft tik Admin; public tik Published prieinamame produkte. Content-Type / nosniff / video range; ZIP maršrutai neliečiami. Nauji failai pašalinami žlugus save, senieji tik po commit ir tik be kitų nuorodų; media pakeitimai audituojami. OS užrakintas nebenaudojamas failas paliekamas su techniniu log įrašu, o ne sugadinamas jau įvykęs commit.
5. **Valiutos patogumas.** Explicit saved preference DB + anonymous cookie; pirmas automatinis parinkimas pagal locale region (en-US USD, en-GB GBP, lt-LT / neutral / unsupported EUR), be geolokacijos. Populated cart išlaiko savo tikrą valiutą; manual switch naudoja tą pačią viso krepšelio ir coupon validaciją. Automatic režimas panaikina explicit preference, nekeičia istorijos ar pilno cart. Mažas select ir renewal puslapiuose, be nuolatinio Set currency mygtuko; no-JS Apply lieka.
6. **Tikra bendra FX kainodara.** `PriceMode` Manual/Automatic/Unavailable produktams, bundles ir renewal offers. Esamos price eilutės migravo į Manual; trūkstamos liko unavailable. Niekas automatiškai nekopijuota ar neįjungta esamiems produktams. EUR base; target manual override, explicit unavailable, zero/free atskirtas. Naujos formos siūlo Auto USD/GBP. `CurrencyCatalog` vienas sprendžia kainą Store/cart/checkout/bundle/renewal/API, užklausos metu naudoja vieną immutable rate set ir nedaro DB/HTTP užklausų Razor cikluose. Decimal → integer minor units, midpoint AwayFromZero prieš sumavimą; JS read-only preview taip pat skaičiuoja BigInt decimal aritmetika. Bundle komponentų suma centais tiksli. Užsakymo/renewal kūrimo transakcijoje rate snapshot paimamas dar kartą (testas imituoja refresh po request preload); pasikeitusi mokėtina suma reikalauja naujos review; order item / renewal saugo conversion provenance, sumą ir ISO; unpaid/confirmed order nepervertinami. Fixed coupon / minimum currency taisyklės išliko, reports neperkonvertuoja istorijos.
7. **ECB kursai.** Perskaityta oficiali https://frankfurter.dev/ v2 dokumentacija; serverio maršrutas `https://api.frankfurter.dev/v2/providers/ecb/rates?base=EUR&quotes=USD,GBP`. Persist source/effective date/retrieved time ir atskiras last refresh status. Validuojami du vienos datos EUR→USD/GBP decimal įrašai, data/size/positive bounds, timeout15s, jokio PII. Fail išsaugo paskutinį sėkmingą rinkinį. Default max age 7 UTC kalendorinės dienos. Be priimtino kurso Auto nepasiekiama su priežastimi. `/admin/exchange-rates` ir CSRF POST refresh, konfigūruojamas 360 min. worker, Testing visada išjungtas.

## Faktinės patikros ir duomenys

- Pradinė pakartota bazė: Web build 0 errors/warnings, **154/154**; Roslyn **5004 / 3934**.
- Galutinis Web build **0 errors/warnings**; visas Tests **184/184**, 0 skipped (+30). SQLite temporary DB/storage, fake HTTP ir controlled time. Nauji ExchangePricingTests / PublicMediaTests / UxRegressionTests apima modes/zero/missing/stale/failure, locale/preference/cart, shared totals/coupon/bundle/renewal/API, immutable snapshots, cover/gif/mp4/webm, replacement/cleanup/concurrent stale media/reference preservation, role/CSRF/draft/public/ranges, tikros licencijos kvotos neliečiančią preview, vieno limito apimtį, selected product ir additive migration. Seni purchase/download/review/renewal/grant/reminder/API testai išliko.
- Tikras Edge: **CREATORVAULT_MEDIA_FX_BROWSER_OK** ir **CREATORVAULT_MEDIA_FX_EXTRA_OK**, 19 užbaigtų patikrų. TEMP `CreatorVault-media-fx-e8e4ca6c9d5c499d9f71006150669b2a`: desktop1440/tablet768/mobile390, keyboard/focus, searchable selector loading/no-results/failure/native no-JS, cover draft→publish, tikri originalūs GIF/MP4/WebM, reduced motion, playback/seeking/206, Move up, manual→auto save, optional compatibility, istorinio order išlikimas, coupon/cart/checkout/confirm, Library ZIP SHA-256 ir cover, renewal currency. JS klaidų nėra; mobile/product/lifecycle screenshots peržiūrėti; laikini serveriai sustabdyti. Pirmi bandymai aptiko ir padėjo ištaisyti Windows GIF handle ir Razor valdiklių ID klaidas.
- Realus anoniminis Frankfurter ECB request **sėkmingai patikrintas atskirai** (2026-12-11 effective date); automatizuoti testai nuo gyvo tiekėjo nepriklauso. Worker nelauktas valandomis / dienomis.
- Prieš development DB migraciją patikrintas serverio nebuvimas. **Atskira** backup komanda exit0: `%TEMP%/LicenseManager.Practice-backups/verified-20261214T132034783218Z.db`; SQLite integrity/FK ir visų table hash OK. Tik po to `20261214130203_AddPublicMediaAndExchangePricing`. SQLite Products rebuild dėl compatibility default pakeitimo: po migracijos **visų 41 ankstesnės business lentelės seni stulpeliai ir eilutės hash identiški**; integrity/FK OK. Taikytos migracijos neperrašytos, private ZIP nejudinti. Modelio pending changes nėra.
- Nepakeista Roslyn metodika: **5470** kvalifikuojamos C# eilutės (**+466** nuo šio pavedimo 5004), **4313** be brace-only (**+379**), 124 įtraukti Core/Web failai. Tests / migrations / generated / tools / console / Razor/JS/CSS / blank/comments / legacy compatibility neįtraukti. DTO/forms/records 485 jau įskaičiuotos. `docs/code-metrics.json` atnaujintas.
- Runtime inventorius **152** (+11): **71 GET / 77 POST / 1 HEAD / 3 ANY**. Identity/static assets/aliases neįskaičiuoti. `actual-endpoints.csv` autoritetingas; senas plan CSV pašalintas, comparison įrankis tai praneša ir neperkuria istorinių mapping failų.

## Rankinė patikra

Paleisti `dotnet run --project LicenseManager.Web --launch-profile https`; bazinis adresas **https://localhost:7001** (HTTP profilis: http://localhost:5232). `{productId}`, `{licenseId}`, `{orderId}` pakeisti tikrais savo testiniais įrašais.

1. Admin `/admin/products` → Edit → `/admin/products/{productId}/edit`: palikti Software compatibility tuščią, Product type pvz. Fonts, EUR base; USD Automatic, GBP Manual arba Unavailable → Save. `/admin/exchange-rates` → Refresh ECB rates; patikrinti effective date / status. Neturint priimtino kurso Auto turi būti unavailable, ne EUR su kitu simboliu.
2. `/admin/products/{productId}/media`: pasirinkti Cover image, PNG/JPEG/WebP, title/alt → Save be Publish. `/products/{productId}` dar rodo seną cover; Media → Edit / publish → Publish → Save. Pakeisti / pašalinti, patikrinti fallback. Atskirai Edit product description → Save neturi resetinti cover.
3. Tame Media puslapyje pridėti gallery image/GIF/MP4/WebM, title/caption/alt, Publish; Move up/down. `/products/{productId}`: thumbnails, Tab/Enter/arrows, video controls/seeking, GIF Play/Stop, reduced-motion static, mobile390. Nepaskelbtas preview public URL turi 404; Admin preview tik Admin.
4. `/admin/reports`: atverti Product, ieškoti ir pasirinkti vardą; tipinimas pats report nepaleidžia, tik Apply. Patikrinti All products, Escape/focus ir selected product po refresh. `/admin/coupons/create` → Specific product → tas pats valdiklis; `/admin/licenses/grant`, `/admin/licenses`, `/admin/license-lifecycle` taip pat.
5. `/Products` / `/products/{productId}`: pasirinkti EUR/USD/GBP, palyginti tikras sumas; Automatic grąžina locale suggestion. Existing full cart neturi tyliai pasikeisti dėl locale; nesant bent vieno target price switch atmetamas su priežastimi. Manual override turi laimėti prieš konversiją.
6. Add to cart → `/cart` coupon apply/remove → `/checkout` → **Place order**. `/Orders/Details/{orderId}` pirma **Unpaid**, tada **Confirm purchase**, po to **Confirmed**. Palyginti total/ISO, pakeisti produkto kainą/kursą ir įsitikinti, kad senas order nesikeičia. Pakeitus kainą iki Place order būtina nauja review.
7. `/Licenses` → **Download ZIP**; mažas informacijos valdiklis atsidaro Tab/Enter arba lietimu. `/Licenses/Details/{licenseId}` → Renew / add downloads → `/licenses/{licenseId}/renew`: valiutos select ir ta pati kainodara. Limit ir key/count apsaugos išlieka. `/admin/licenses/{licenseId}` → individual Limit → patikrinti, kad kito kliento limitas ir planas nesikeičia.
8. `/admin/license-lifecycle?Status=expiring30`, `/admin/reports`, `/Licenses`, `/Orders`: susiaurinti iki390 px; Status tekstas pilnas, kontrolės persikelia į eilutes, nėra page overflow. `/Home/Privacy`, checkout, order, renewal ir reports neturi academic/simulated UI notice.

## Ribotumai

Tikras mokėjimo tiekėjas neįdiegtas. Video netranskoduojami: atkūrimas priklauso nuo naršyklės palaikomų kodekų; patikrintas Edge (MP4/H.264 ir WebM/VP8), ne Safari/Firefox ar fiziniai telefonai. Production/proxy/multi-instance apkrovos ir crash/power-loss failų orphan surinkimas netikrinti; normal save/rollback/file cleanup testuoti. Vietinė saugykla ir SQLite išlieka vieno serverio sprendimas. Auto kainos reikalauja priimtino kurso; senos trūkstamos kainos tyčia neįjungiamos. Jokių nebaigtų prašytų funkcijų neliko; šios ribos yra patikrų / techninio modelio ribos.

Siūlomas commit: `Patobulinti CreatorVault UX, medijos valdymą ir automatinę valiutų kainodarą`.

---

# Ankstesnė faktinė ataskaita (istorija; naujausi rezultatai aukščiau)

# Licencijų valdymo papildymo faktinė ataskaita

2026-12-14 (Europe/Vilnius). Pradinis Git medis švarus, HEAD `ae2ee11`, SDK 10.0.401. Prieš pakeitimus build 0/0, **135/135**, pakartotas nepakeistas Roslyn matavimas **4053 kvalifikuojamos / 3178 be brace-only**. Žemiau — dabartinis rezultatas; ankstesnis C etapas paliktas istorijoje. Commit / push / merge neatlikti.

## Įgyvendinta nuo domeno iki UI

1. **Stale moderavimas:** `ReviewModerationForm.Revision`, abiejų Admin detail formų hidden Revision ir `ReviewService.ModerateAsync` patikra prieš status / reason / audit pakeitimą. Pasenęs A → B approve arba reject grąžina reikalavimą vėl atverti dabartinį tekstą; DB Revision concurrency token išliko. B lieka Pending, neatsiranda sprendimo auditas.
2. **Pratęsimai / papildoma kvota:** `RenewalOffer`, `RenewalPrice`, `RenewalPurchase`, `RenewalHistory`; `RenewalOfferService`, `RenewalService` ir MVC valdikliai / Razor. Offer turi planą, naudą, atskiras currency kainas, archive / active, revision ir audit. Customer Library / License details veda į eligible offers / peržiūrą. DataProtection owner-bound 30 min. review, offer / license / amount fingerprint, perskaičiavimas tame pačiame order creation sandoryje. `OrderOrigin.Renewal=2` išskirtas iš Purchase=0 / AdminGrant=1, originalūs skaičiai nepakeisti. Unpaid → simulated Paid, coupons netaikomi. Originalus raktas, DownloadCount / istorija ir pirkimas nesikeičia; didinamas DownloadLimit, finite expiry nuo max(esamo expiry, UTC payment time), perpetual lieka perpetual ir reikalauja papildomos kvotos. Expired priimama tik jei atkuriama ir galiojanti data, ir likusi kvota. Blocked / suspended / foreign atmetami. Applied history PK=OrderId, payment / license / history / audit / notification atominiai; replay nedubliuoja, du teisėti concurrent mokėjimai kaupia naudą. DB busy saugiai grąžina Retry. Renewal nekuria OrderItem ar naujo License. Dabartinių offer pakeitimai po order nekeičia priimtos kopijos. Istorija su offer / UTC datų / currency filtrais ir ribotu puslapiavimu.
3. **CSV grant:** `GrantImportBatch/Row`, `GrantImportService`, `GrantImportsController`. Sample → upload → server validation / typed preview → aiškus confirm → completed rows ir batch history. UTF-8 iki 1 MB / 100 data rows, BCL TextFieldParser palaiko quoted / multiline CSV. Registruotas email ir stabilus Product.Id; jokio custom key ar auto paskyros. Override limit 0–1,000,000, days 0–3650 (0=perpetual), blank=plano kopija; rodoma efektyvi nauda. Klaidos turi eilutę, duplicate row atmetama, existing ownership įspėjama ir reikalauja allowExisting. 30 min. preview DB priklauso Admin, signature / route / admin / expiry tikrinami, raw failas nesaugomas. Confirm vėl patikrina account / product / plan terms / ownership ir visą batch prieš pirmą grant. Idempotentinis batch, vienas sandoris ir bendras refaktorizuotas `LicenseAdminService.GrantWithinTransactionAsync`, be nested transaction / antros grant taisyklių versijos. Grants nėra revenue. Preview ir results prieinami tik sukūrusiam Admin.
4. **Lifecycle / reminders:** `/admin/license-lifecycle`, 7 / 30 dienų, expired / exhausted, customer / product / UTC date / text filtrai ir bounded pages. Library artėjančio galiojimo pranešimas; reset flow išliko. `ExpiryReminderService` scoped / TimeProvider, 200 eilučių round-robin batch, persisted cursor / receipt unique LicenseId+ExpiryVersion+Kind. Langai: <=7 ir >1 diena, <=1 diena ir >0, expired <=now; pavėluotai nekuria senų pre-expiry pranešimų. Skips perpetual / suspended / unavailable owner. Nauja expiry versija ir vėlesnis reminder langas seną notification pažymi Superseded ir read, o naujos teisėtos datos receipt neslopinamos. Renewal ir Admin expiry pakeitimai supersede toje pačioje transakcijoje. Manual POST / worker procesai serializuojami SQLite; run state / outcome / count, audit realiam Admin / system actor. Hosted worker konfigūruojamas, default disabled ir Testing aplinkoje išjungtas; nėra email / external scheduler. Worker klaida neišsaugo dalinių reminders ir nenutraukia vėlesnių bandymų, jei nepavyksta įrašyti failure state.
5. **Sąlyginė rotacija:** po pirmų modulių **149/149** ir matavimo **4849** įjungta autorizuota papildoma apimtis. Tas pats `ApiKeyService` secret generator, SHA-256, once-only no-store response; keep/reduce scopes, 0 / 15 / 60 min. overlap, senas key neperžengia ankstesnio expiry, naujas išlaiko pradinį expiry. ReplacesKeyId unique ir sandoris saugo nuo antros rotacijos. Metadata / expiry / retiring UTC / revoke matomi UI. CSRF protected Revoke all confirmation, audit be secret / hash, owner ir blocked / API schemes / per-account rate limit išlaikyti. Create ir revoke lifecycle irgi audituojami.

Pagrindiniai failai: Core `Renewal.cs`, `GrantImport.cs`, `LicenseReminders.cs`, papildyti `License`, `Order`, `OrderItem`, `ApiKey`, `Notification`; Web Services `RenewalService.cs`, `RenewalOfferService.cs`, `GrantImportService.cs`, `ExpiryReminderService.cs`, `LicenseLifecycleService.cs`, `ApiKeyService.cs`, `ReviewService.cs`, `UtcDateRange.cs`; atitinkami customer / Admin controllers, ViewModels ir Razor; `Program.cs` DI / hosted registration. Reports ir Integration API grąžina renewal origin / snapshots / tikslų total, Reports / CSV atskira Purchase / Renewal currency breakdown; Grant ne revenue. Verified purchaser review taisyklė lieka tik Paid Purchase — AdminGrant ar renewal jo nepakeičia.

## Patikros (atliktos)

| Patikra | Faktas |
|---|---|
| Pradinis build / visas testas / Roslyn | 0 errors/warnings, 135/135; 4053 / 3178 |
| Final Web build su restore | **0 errors / warnings**, exit 0 |
| Final visas Tests | **154/154**, 0 skipped, exit 0; +19 nuo pradinio rinkinio |
| Schema | 3 naujos migracijos; has-pending-model-changes: nėra |
| Native Edge | `LICENSE_LIFECYCLE_BROWSER_OK`, du pilni izoliuoti scenarijai, paskutinis ir su history currency filtru |
| Git diff --check | Be whitespace klaidų; LF/CRLF įspėjimas nėra build klaida |
| Runtime metadata / compare | **141 = 65 GET + 72 POST + 1 HEAD + 3 Home ANY**; +23 nuo 118. Visi 92 seni suplanuoti funkcijų atitikmenys išliko |
| Roslyn naudojamas kodas | **5004**; be brace-only **3934**; nuo bazės **+951 / +756** |

Naujos / sustiprintos regresijos: stale approve ir reject per atskirus tikrus HTTP requests / scopes; renewal exact EUR/USD money, immutable offer, owner / blocked / suspended / expired / perpetual / archived historical plan / unknown plan, price-change review, cancel / replay / dvi nepriklausomos DbContext ir rollback su SQLite trigger, retry po writer lock / history filters; CSV quote / newline / duplicate / bad header / size / overrides / owner-bound token / tamper / expiry / blocked-after-preview / changed terms / audit failure / concurrent confirm / real multipart HTTP / CSRF; reminders valdomu laiku prieš ribą / ties 7 ir 1 diena / expired / late run / dedup / superseded / new renewal version / blocked / perpetual / two independent processors / Admin CSRF; key reduction / escalation / owner / overlap expiry / repeat / one-time / revoke-all confirmation / CSRF / audit secrecy. Visos senos purchase / coupon / bundle / currency / protected ZIP / quota / ticket replay / reset / owner regresijos išlaikytos.

Edge: admin offer su 10.01 EUR / 12.03 USD ir plano pasirinkimu, realus pirminis purchase / Published ZIP, A perskaityta → customer B → senas Approve atmestas → naujas B Approve, 5 dienų expiry manual reminder / notification, kvota išnaudota → renewal preview 1→3 / 1 used → unpaid / paid → tas pats raktas / naujas ZIP SHA-256, reminder Superseded, renewal history / EUR↔USD filter, CSV existing-ownership pasirinkimas / du realūs grant results, report Purchase / Renewal atskyrimas, tikrų key header overlap / revoke-all 401. Desktop 1440×1000 / mobile 390×844, native Account Enter / ArrowDown, nėra overflow / JS klaidų, screenshots peržiūrėti. Artefaktai `C:\Users\povil\AppData\Local\Temp\CreatorVault-lifecycle-final-5fca00dd6ca3458f8869e5ca3cf26a2f`; ankstesniame TEMP root yra pirmas scenarijus. Visi savo serveriai sustabdyti. Paskutinė archived-plan / unknown-plan taisyklė padengta final SQLite testais; normalios UI eigos šiuo pakeitimu nekeistos.

## Duomenų apsauga ir migracijos

Prieš taikymą CIM patikrinta: susijusio Web serverio nėra. **Atskira** backup komanda exit 0: `%TEMP%\LicenseManager.Practice-backups\verified-20261214T003748085897Z.db`, SQLite backup API / integrity / FK / lentelių hash verified. Tik po jos atskira EF komanda. Pritaikytos `20261214002346_AddRenewalsAndReminders`, `20261214002832_AddGrantImports`, `20261214003451_AddApiKeyRotation`. Senos taikytos migracijos neperrašytos, DB / uploaded ZIP / DataProtection raktai netrinti.

AddApiKeyRotation prideda nullable self-FK ir SQLite atlieka EF sugeneruotą lentelės rebuild su kopijavimu; EF aiškiai perspėja apie PRAGMA ne visą transakciškumą. Sandbox EventLog prieiga sustabdė pirmą vykdymą prieš šį rebuild; oficialus require_escalated pakartojimas užbaigė tik likusią migraciją, nebuvo jokių rankinių down / schema taisymų ar OS saugumo pakeitimų. **Po visų migracijų palygintos visos 33 ankstesnės business lentelės pagal būtent senus stulpelius: eilučių skaičius ir SHA-256 sutampa**, integrity/FK OK. Plan ID backfill pildo tik naują stulpelį pagal istorinio plano vardo atitikmenį; dabartinio produkto plano spėjimu nekopijuoja. Neatpažįstama sena plan kopija lieka null ir klientui rodomas tikslus support paaiškinimas. Archyvuotas originalus planas savaime neužkerta kelio aktyviam renewal offer, nes archyvavimas riboja naujus produktų pirkimus, o ne naikina esamas licencijas.

2026-12-08 before-backup incidentas lieka žemiau kaip ankstesnio C etapo istorija; **šiame pavedime backup-before-migration procedūra įvykdyta ir before/after patvirtinta**.

## Matavimas ir endpointai

Nepakeista `tools/Measure` Roslyn metodika: syntax comments, ne regex; bin/obj/tools/console/Tests/Migrations/Snapshot/Razor/CSS/JS ne kvotoje. 3 Identity adapters / MVC Error template / compatibility CheckoutViewModel ir žinomi legacy metodai / constructor konservatyviai išimami kaip prieš pavedimą. Pilnas `code-metrics.json` per failą ir kartu `endpoint-comparison.csv` / `additional-endpoints.json` atnaujinti iš realios programos. Matavimas yra statinio prijungto kodo inventorius, ne runtime coverage analizatorius.

**5004 > 5000 pagal tą pačią kvalifikuojamą metodiką kaip 4053 bazė.** Iš jų **3934** be vien skliaustų / ; eilučių; neteigiu, kad 5000 algoritminių veiksmų ar 5000 be struktūrinių eilučių. Naudojami DTO/form validation / records sudaro 466 code ir jau yra bendroje sumoje, ne pridedami antrą kartą. Naujas kodas nenaudoja generated scaffolding, blanket abstractions ar testų eilutėmis neperžengia ribos.

| Failo pagrindinis vaidmuo | Failai | Used code | Used be brace-only |
|---|---:|---:|---:|
| Composition | 1 | 135 | 123 |
| Domain | 22 | 622 | 468 |
| HTTP adapters | 34 | 1000 | 773 |
| Persistence | 2 | 234 | 212 |
| Services | 40 | 2609 | 2048 |
| UI models / DTO | 17 | 404 | 310 |

23 nauji MVC metodų/route įrašai: renewal offers 6, customer renewals 5, CSV imports 6, lifecycle 2, key rotation/revoke-all 4. Inventoriuje reali rolė / Identity arba API scheme / policies / antiforgery. Senų 92 funkcijų palyginimas naudoja tuos pačius 4 dokumentuotus MVC route mapping, ne teigia identiškus literal URL. Identity Razor Pages / static / MVC alias alternatyvos nepadaugintos.

<details><summary>Dabartiniai įtraukti Core/Web failai (pilna išvestis JSON)</summary>

| Failas | Physical | Nonempty | Code | Compatibility | Used | Used be brace-only |
|---|---:|---:|---:|---:|---:|---:|
| LicenseManager.Core/ApiKey.cs | 15 | 15 | 15 | 0 | 15 | 13 |
| LicenseManager.Core/AuditEntry.cs | 20 | 20 | 20 | 0 | 20 | 16 |
| LicenseManager.Core/Bundle.cs | 29 | 29 | 29 | 0 | 29 | 21 |
| LicenseManager.Core/Category.cs | 7 | 7 | 7 | 0 | 7 | 5 |
| LicenseManager.Core/Commerce.cs | 48 | 45 | 45 | 0 | 45 | 35 |
| LicenseManager.Core/DemoSeedRun.cs | 5 | 5 | 5 | 0 | 5 | 3 |
| LicenseManager.Core/DownloadAttempt.cs | 18 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Core/DownloadTicket.cs | 13 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Core/GrantImport.cs | 31 | 31 | 31 | 0 | 31 | 27 |
| LicenseManager.Core/License.cs | 150 | 123 | 117 | 21 | 96 | 64 |
| LicenseManager.Core/LicensePlan.cs | 9 | 9 | 9 | 0 | 9 | 7 |
| LicenseManager.Core/LicenseReminders.cs | 18 | 18 | 18 | 0 | 18 | 14 |
| LicenseManager.Core/Notification.cs | 12 | 12 | 12 | 0 | 12 | 10 |
| LicenseManager.Core/Order.cs | 93 | 76 | 73 | 0 | 73 | 49 |
| LicenseManager.Core/OrderItem.cs | 63 | 55 | 51 | 0 | 51 | 39 |
| LicenseManager.Core/OrderPaymentStatus.cs | 6 | 6 | 6 | 0 | 6 | 4 |
| LicenseManager.Core/Product.cs | 63 | 54 | 54 | 0 | 54 | 36 |
| LicenseManager.Core/ProductRelease.cs | 17 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Core/Renewal.cs | 44 | 44 | 43 | 0 | 43 | 35 |
| LicenseManager.Core/Review.cs | 17 | 17 | 17 | 0 | 17 | 15 |
| LicenseManager.Core/StorefrontUx.cs | 15 | 15 | 14 | 0 | 14 | 10 |
| LicenseManager.Core/Support.cs | 31 | 31 | 31 | 0 | 31 | 27 |
| LicenseManager.Web/Areas/Admin/Controllers/ActivityController.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Areas/Admin/Controllers/AdminController.cs | 24 | 22 | 22 | 0 | 22 | 18 |
| LicenseManager.Web/Areas/Admin/Controllers/AuditController.cs | 18 | 16 | 16 | 0 | 16 | 12 |
| LicenseManager.Web/Areas/Admin/Controllers/BundlesController.cs | 30 | 29 | 29 | 0 | 29 | 25 |
| LicenseManager.Web/Areas/Admin/Controllers/CategoriesController.cs | 18 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Web/Areas/Admin/Controllers/CouponsController.cs | 37 | 35 | 35 | 0 | 35 | 27 |
| LicenseManager.Web/Areas/Admin/Controllers/CustomersController.cs | 20 | 18 | 18 | 0 | 18 | 14 |
| LicenseManager.Web/Areas/Admin/Controllers/DownloadsController.cs | 11 | 9 | 9 | 0 | 9 | 7 |
| LicenseManager.Web/Areas/Admin/Controllers/GrantImportsController.cs | 41 | 40 | 40 | 0 | 40 | 30 |
| LicenseManager.Web/Areas/Admin/Controllers/LicensePlansController.cs | 14 | 12 | 12 | 0 | 12 | 10 |
| LicenseManager.Web/Areas/Admin/Controllers/LicensesController.cs | 36 | 34 | 34 | 0 | 34 | 26 |
| LicenseManager.Web/Areas/Admin/Controllers/LifecycleController.cs | 24 | 23 | 23 | 0 | 23 | 17 |
| LicenseManager.Web/Areas/Admin/Controllers/OptionsController.cs | 16 | 14 | 14 | 0 | 14 | 10 |
| LicenseManager.Web/Areas/Admin/Controllers/ProductsController.cs | 52 | 48 | 48 | 0 | 48 | 36 |
| LicenseManager.Web/Areas/Admin/Controllers/ReleasesController.cs | 50 | 47 | 47 | 0 | 47 | 35 |
| LicenseManager.Web/Areas/Admin/Controllers/RenewalOffersController.cs | 37 | 36 | 36 | 0 | 36 | 28 |
| LicenseManager.Web/Areas/Admin/Controllers/ReportsController.cs | 21 | 20 | 20 | 0 | 20 | 16 |
| LicenseManager.Web/Areas/Admin/Controllers/ReviewsController.cs | 16 | 14 | 14 | 0 | 14 | 12 |
| LicenseManager.Web/Areas/Admin/Controllers/SupportController.cs | 24 | 22 | 22 | 0 | 22 | 18 |
| LicenseManager.Web/Controllers/ApiKeysController.cs | 51 | 49 | 49 | 0 | 49 | 36 |
| LicenseManager.Web/Controllers/BundlesController.cs | 24 | 23 | 23 | 0 | 23 | 19 |
| LicenseManager.Web/Controllers/CartController.cs | 66 | 64 | 64 | 0 | 64 | 50 |
| LicenseManager.Web/Controllers/CurrencyController.cs | 23 | 21 | 21 | 0 | 21 | 15 |
| LicenseManager.Web/Controllers/DownloadsController.cs | 42 | 40 | 40 | 0 | 40 | 34 |
| LicenseManager.Web/Controllers/HomeController.cs | 24 | 20 | 20 | 0 | 20 | 12 |
| LicenseManager.Web/Controllers/IntegrationController.cs | 27 | 25 | 25 | 0 | 25 | 21 |
| LicenseManager.Web/Controllers/LicensesController.cs | 30 | 27 | 27 | 0 | 27 | 21 |
| LicenseManager.Web/Controllers/NotificationsController.cs | 18 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Web/Controllers/OrdersController.cs | 89 | 79 | 79 | 0 | 79 | 59 |
| LicenseManager.Web/Controllers/ProductsController.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Controllers/ReleasesController.cs | 16 | 14 | 14 | 0 | 14 | 10 |
| LicenseManager.Web/Controllers/RenewalsController.cs | 51 | 50 | 50 | 0 | 50 | 37 |
| LicenseManager.Web/Controllers/ReviewsController.cs | 33 | 31 | 31 | 0 | 31 | 25 |
| LicenseManager.Web/Controllers/SupportController.cs | 54 | 52 | 52 | 0 | 52 | 39 |
| LicenseManager.Web/Data/AdminSetup.cs | 61 | 49 | 47 | 0 | 47 | 33 |
| LicenseManager.Web/Data/AppDbContext.cs | 215 | 199 | 187 | 0 | 187 | 179 |
| LicenseManager.Web/Program.cs | 167 | 143 | 135 | 0 | 135 | 123 |
| LicenseManager.Web/Services/AccountAccess.cs | 41 | 39 | 38 | 0 | 38 | 26 |
| LicenseManager.Web/Services/AdminActivityService.cs | 29 | 27 | 26 | 0 | 26 | 22 |
| LicenseManager.Web/Services/ApiKeyAuthentication.cs | 31 | 29 | 29 | 0 | 29 | 23 |
| LicenseManager.Web/Services/ApiKeyService.cs | 133 | 131 | 131 | 0 | 131 | 103 |
| LicenseManager.Web/Services/AuditReader.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Services/AuditService.cs | 23 | 20 | 19 | 0 | 19 | 13 |
| LicenseManager.Web/Services/BundleService.cs | 104 | 102 | 101 | 0 | 101 | 80 |
| LicenseManager.Web/Services/CartService.cs | 61 | 59 | 59 | 0 | 59 | 47 |
| LicenseManager.Web/Services/CatalogService.cs | 29 | 26 | 26 | 0 | 26 | 20 |
| LicenseManager.Web/Services/CategoryService.cs | 36 | 33 | 33 | 0 | 33 | 27 |
| LicenseManager.Web/Services/CheckoutReviewService.cs | 24 | 22 | 22 | 0 | 22 | 16 |
| LicenseManager.Web/Services/CouponService.cs | 121 | 117 | 117 | 0 | 117 | 95 |
| LicenseManager.Web/Services/CurrencyCatalog.cs | 36 | 33 | 33 | 0 | 33 | 23 |
| LicenseManager.Web/Services/CurrencySelection.cs | 17 | 15 | 15 | 0 | 15 | 11 |
| LicenseManager.Web/Services/CustomerService.cs | 76 | 72 | 72 | 0 | 72 | 58 |
| LicenseManager.Web/Services/DemoSeedService.cs | 84 | 82 | 80 | 0 | 80 | 68 |
| LicenseManager.Web/Services/DownloadEligibility.cs | 17 | 15 | 15 | 0 | 15 | 11 |
| LicenseManager.Web/Services/DownloadService.cs | 128 | 119 | 117 | 0 | 117 | 97 |
| LicenseManager.Web/Services/ExpiryReminderService.cs | 105 | 103 | 100 | 0 | 100 | 74 |
| LicenseManager.Web/Services/GrantImportService.cs | 145 | 143 | 142 | 0 | 142 | 114 |
| LicenseManager.Web/Services/IntegrationService.cs | 49 | 47 | 47 | 0 | 47 | 35 |
| LicenseManager.Web/Services/IPurchaseService.cs | 23 | 15 | 14 | 2 | 12 | 10 |
| LicenseManager.Web/Services/LibraryService.cs | 53 | 49 | 48 | 0 | 48 | 36 |
| LicenseManager.Web/Services/LicenseAdminService.cs | 125 | 123 | 122 | 0 | 122 | 96 |
| LicenseManager.Web/Services/LicenseLifecycleService.cs | 42 | 41 | 41 | 0 | 41 | 34 |
| LicenseManager.Web/Services/LicensePlanService.cs | 41 | 39 | 39 | 0 | 39 | 29 |
| LicenseManager.Web/Services/LocalFileStorage.cs | 95 | 87 | 87 | 0 | 87 | 65 |
| LicenseManager.Web/Services/NamedChoicesService.cs | 18 | 16 | 15 | 0 | 15 | 13 |
| LicenseManager.Web/Services/NotificationService.cs | 48 | 45 | 43 | 0 | 43 | 33 |
| LicenseManager.Web/Services/PricingService.cs | 54 | 51 | 51 | 0 | 51 | 41 |
| LicenseManager.Web/Services/ProductAdminService.cs | 99 | 90 | 90 | 0 | 90 | 68 |
| LicenseManager.Web/Services/PurchaseOutcome.cs | 14 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Web/Services/PurchaseService.cs | 265 | 239 | 236 | 11 | 225 | 178 |
| LicenseManager.Web/Services/ReleaseService.cs | 81 | 77 | 77 | 0 | 77 | 57 |
| LicenseManager.Web/Services/RenewalOfferService.cs | 62 | 60 | 60 | 0 | 60 | 48 |
| LicenseManager.Web/Services/RenewalService.cs | 160 | 158 | 158 | 0 | 158 | 126 |
| LicenseManager.Web/Services/ReportService.cs | 85 | 82 | 81 | 0 | 81 | 67 |
| LicenseManager.Web/Services/ReviewService.cs | 66 | 64 | 64 | 0 | 64 | 50 |
| LicenseManager.Web/Services/SupportService.cs | 133 | 131 | 131 | 0 | 131 | 101 |
| LicenseManager.Web/Services/UtcDateRange.cs | 15 | 14 | 13 | 0 | 13 | 9 |
| LicenseManager.Web/ViewModels/AdminActivityModels.cs | 4 | 4 | 4 | 0 | 4 | 4 |
| LicenseManager.Web/ViewModels/AdminLists.cs | 25 | 21 | 21 | 0 | 21 | 15 |
| LicenseManager.Web/ViewModels/CatalogModels.cs | 32 | 27 | 27 | 0 | 27 | 19 |
| LicenseManager.Web/ViewModels/CouponModels.cs | 34 | 32 | 32 | 0 | 32 | 30 |
| LicenseManager.Web/ViewModels/CreateProductViewModel.cs | 24 | 23 | 23 | 0 | 23 | 19 |
| LicenseManager.Web/ViewModels/DownloadModels.cs | 45 | 41 | 41 | 0 | 41 | 29 |
| LicenseManager.Web/ViewModels/GrantImportModels.cs | 10 | 9 | 9 | 0 | 9 | 7 |
| LicenseManager.Web/ViewModels/LicenseAdminModels.cs | 56 | 54 | 54 | 0 | 54 | 38 |
| LicenseManager.Web/ViewModels/MyLicenseViewModel.cs | 26 | 20 | 19 | 0 | 19 | 17 |
| LicenseManager.Web/ViewModels/OrderDetailsViewModel.cs | 35 | 27 | 25 | 0 | 25 | 21 |
| LicenseManager.Web/ViewModels/PurchaseListsViewModel.cs | 26 | 23 | 23 | 0 | 23 | 17 |
| LicenseManager.Web/ViewModels/ReleaseModels.cs | 35 | 29 | 29 | 0 | 29 | 21 |
| LicenseManager.Web/ViewModels/RenewalModels.cs | 32 | 29 | 29 | 0 | 29 | 23 |
| LicenseManager.Web/ViewModels/ReviewModels.cs | 22 | 20 | 20 | 0 | 20 | 14 |
| LicenseManager.Web/ViewModels/ShoppingModels.cs | 6 | 4 | 4 | 0 | 4 | 4 |
| LicenseManager.Web/ViewModels/SupportModels.cs | 39 | 36 | 36 | 0 | 36 | 26 |
| LicenseManager.Web/ViewModels/UiLabels.cs | 9 | 8 | 8 | 0 | 8 | 6 |

</details>

## Ribos / neatlikta

Production / proxy / multi-instance load ir jūsų tikros paskyros browser nebandyti; visi automatiniai duomenys TEMP / fake. Worker TimeProvider logika testuota tiesiogiai be laukimo realiomis dienomis; ilgalaikis OS procesas nebuvo paliktas dienoms. Hosted worker default disabled, įjunkite tik sąmoningai (README); 200 per-run cursor batch, labai dideliam kiekiui priminimas gali patekti į vėlesnį batch. Testing worker neįsijungia. Netinkamai susietos istorinio plano licencijos negauna spėjamo renewal — reikalingas patikimas istorijos atkūrimas per atskirą Admin darbą. Tai saugesnė riba negu keisti originalų planą. No real payment / FX / external emails; kvota transfer starts, ne patvirtintas pilnas gavimas. Key overlap daugiausia 60 min., naujas key neilgins ankstesnio expiry. CSV preview 30 min.; naujas upload nėra to paties batch idempotentinis replay, todėl existing ownership vis tiek aiškiai tikrinama.

## Siūlomi naudotojo browser žingsniai (nepriskirti jūsų atliktiems)

Paleiskite `dotnet run --project LicenseManager.Web --launch-profile https`, bazė `https://localhost:7001`.

1. Admin `/admin/renewal-offers/create`: vardas, planas, days / transfer starts, atskiros EUR/USD/GBP kainos, reason → Save. `/admin/renewal-offers` Edit / Archive / Activate su auditu. Tuščia kaina reiškia unavailable, ne 0.
2. Customer `/Licenses` → **Renew / add downloads** konkrečiai savo licencijai, pvz. `/licenses/1/renew` → **Review renewal** `/licenses/1/renew/1`. Patikrinkite seną/naują expiry ir limit, kainą / currency → **Create unpaid renewal order**. Gauto `/Orders/Details/{orderId}` **Complete simulated payment** → `/Licenses/Details/{licenseId}`; key / used count tie patys, padidėję limit / galiojimas. `/licenses/{licenseId}/renewals` istorija / currency / dates; cancellation palieka seną licenciją.
3. Admin `/admin/license-imports/sample` CSV pavyzdys, `/admin/license-imports/upload`: savo registruotas email / Product ID iš `/admin/products`, iki 100 rows / 1MB → Validate and preview. Patikrinkite vardus / terms / row errors / ownership, jei reikia pažymėkite intentional additional license → **Confirm all grants**. `/admin/license-imports` istorija, konkrečiame batch Result tiesioginis License link; resubmit nesukuria antro batch grant.
4. `/admin/license-lifecycle`: 7 / 30 days / expired / exhausted filtrai, named customer/product / UTC range → **Run reminder check**. Kliento `/notifications` produkto reminder su nuoroda. Po expiry keitimo / renewal senas reminder Superseded/read, naujos galiojimo datos ateityje neslopinamos. Reset prašymas tebėra savo licencijos exhausted būsenoje.
5. `/settings/api-keys` → **Rotate key** savo aktyviam raktui → keep/reduce scopes / immediate, 15 arba 60 min. → vienkartinis replacement. Senas / naujas metadata matomi, iki overlap pabaigos abu veikia su savo teisėmis. **Revoke all my API keys** → checkbox confirmation → nė vienas nebeveikia. Tik laikinais raktais; secret nefotografuokite / necommitinkite.
6. Dvi sesijos: Admin `/admin/reviews/{id}` mato A, customer `/products/{productId}` pakeičia į B, Admin tame pačiame sename puslapyje Approve / Reject: aiški žinutė ir lieka Pending. Tik naujai atvertas B gali būti patvirtintas.
7. `/admin/reports` ir `/admin/reports/export`: Purchase / Renewal sumos atskirose currency grupėse, grant nėra revenue. 390 px: Tab / Enter / ArrowDown navigacija, renewal / CSV / lifecycle / key formos be horizontalaus overflow. Svetimo license / batch / key ID nesuteikia prieigos.

Siūlomas commit: **Plėsti licencijų valdymą ir apsaugoti atsiliepimų moderavimą**.

---

# Ankstesnio C etapo istorija (2026-12-08, ne dabartiniai skaičiai)

# C bloko faktinė ataskaita

2026-12-08, Europe/Vilnius. Pradinis HEAD `b9ce6fb`, šaka nekeista, pradinis Git medis švarus, SDK 10.0.401. Naudotojo A / B ir English UI išsaugoti. Jokių commit / push / merge. **C funkcinė apimtis įgyvendinta; 5001 C# eilučių apimties kriterijus nepasiektas.** Žemiau atskirai pažymėtas duomenų kopijos procedūros incidentas.

## Veikiantys pakeitimai

- Currency select tik Store / produkto / rinkinio / Cart / Checkout puslapiuose, ne `/`. Pasirinkimas automatiškai siunčia esamą CSRF POST. Nėra matomo Set currency mygtuko; be JS tik noscript Apply currency. Rodomos DB nustatytos USD kainos arba tiksli unavailable priežastis, ne pervadinta EUR suma. Atmestas switch išlaiko ankstesnę cart valiutą. Range decimal ribos nuskaitytos invariant culture, nepriklausomai nuo OS lokalės.
- `/settings/api-keys`: owner metadata paieška / status filtrai / po 20, kurti ir revoke su CSRF, vardas / scopes / UTC expiry / last-used / revoked, pilnas 32 baitų secret tik viename no-store kūrimo atsakyme, DB tik SHA-256 ir prefix. Atskira ApiKey schema / policies, ne cookie-only. Viešas catalog ir savininko orders / licenses / minimal validate, ribotas puslapiavimas, ProblemDetails 401 / 403 / 404 / 429. 60/min savininkui per visus raktus; catalog pagal remote address, proceso atmintyje. Pinigai amountMinor / currency / precision, laikas UTC su Z.
- `/admin/dashboard`, `/admin/reports`, `/admin/reports/export`: parametrizuoti SQLite INTEGER agregatai, tikros lentelės, UTC `[From,To)` iki 366 dienų, vardinis product / order status filtras, Paid Purchase sumos pagal istorinę valiutą, licencijų būsenos, transfer starts / denials / priežastys, open support, top 100 produktų grupių. Vienas ReportService HTML / UTF-8 CSV su formula injection / quotes / newline apsauga. Esamas nekintamas Audit panaudotas, ne dubliuotas.
- `--seed-demo` tik Development, aiški CLI, jokio startup seed / automatinės migracijos. UserManager / RoleManager, slaptažodis env / Secrets, idempotentinis marker ir vardų kolizijos apsauga, 12 naujų demo produktų / 3 kategorijos / planas, 3 fake paskyros, 13 tikrų private sample ZIP (2 pirmo produkto versijos, 1 draft), 2 kuponai, order / license / support / review / notification būsenos ir demo bundle. Vienas DB sandoris, failai pašalinami jei seed žlunga.
- Sąlyginis plano papildymas — `/bundles` ir `/admin/bundles`: audituotas create / edit / archive / restore, 2–20 vardinių produktų, atskiros valiutų kainos, tikra cart / checkout / payment integracija. Tikslus centų paskirstymas 1001 → 501 + 500, jokių tylių overlap pardavimų. Užsakymo rinkinio / komponentų / plano kopijos, viena licencija komponentui, tas pats coupon / payment / notification sandoris, replay neliečia naujo cart. Edit nekeičia senų order.
- English navigation / primary actions / empty states / keyboard focus / mobile, tamsi graphite / violet išliko. Account meniu API keys; Store antrinė Browse bundles; Admin Dashboard & reports ir Bundles. My Library tiesioginis Download ZIP ir upload → draft → publish išsaugoti.

Pagrindiniai failai: `ApiKeyService`, `ApiKeyAuthentication`, `IntegrationService` / `IntegrationController`; `ReportService` / Admin `ReportsController`; `DemoSeedService`; `BundleService`, abiejų sričių `BundlesController`, Core `Bundle`, `OrderItem` kopijos ir esamos `PricingService` / `PurchaseService` / `CartService`. Razor / CSS / JS integruoti į esamus layout; nėra naujo frontend framework ar mokamos priklausomybės. Sprendimų kontraktai D025–D029.

## Realiai atliktos patikros

| Patikra | Rezultatas |
|---|---|
| `dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj` | Exit 0, 0 errors / warnings; restore up-to-date |
| `dotnet test .\Tests\LicenseManager.Tests.csproj` | **135/135**, 0 skipped; 124 pradinių + 11 naujų atvejų |
| Paskutinės tik tekstinės filtered empty-state pataisos build / IntegrationApiTests | Build 0 errors / warnings, **3/3** |
| `dotnet ef migrations has-pending-model-changes --no-build` iš Web | Nėra pending model changes |
| Runtime metadata export / compare | 118 įrašų; 92/92 planuotų funkcijų su 4 dokumentuotais MVC route atitikmenimis; literal path skirtumai žemiau |
| Roslyn matavimas | Atkuriamas tools/Measure, JSON per failą docs/code-metrics.json; tikras rezultatas žemiau |
| Dev CLI naujoje TEMP DB | `data created` → `already exists; no changes made`; tikri ZIP, verified backup tool integrity/FK / visų lentelių hash sutampa |
| `git diff --check` | Jokių whitespace klaidų; core.autocrlf įspėjimai apie LF/CRLF nėra build klaidos |

Nauji testai: StorefrontUx currency Home / USD / page consistency; IntegrationApi (3) vienkartinis secret / hash / scopes / owner / cookie-only / CSRF / revoke / expiry / blocked / rate across keys / minimal foreign validate / UTC-money / 404 / filters; Reports (2) žinomos EUR 901 ir USD 1200 minor net sumos, grants, datos ties riba, tuščias intervalas, Admin HTML/CSV, formula escape; DemoSeed (1) Development guard / pakartojimas / fake users / ZIP hash; Bundles (4) tikslūs centai / kuponas / kopijos / licenses / replay / overlap / missing currency / changed-review / rollback su tikru SQLite trigger / auth / CSRF.

Išlaikytos ankstesnės owner / CSRF / pirkimo pay-pay / pay-cancel / kupono paskutinio use / reset concurrency / dviejų nepriklausomų DbContext paskutinė download kvota / ticket replay / missing ZIP / suspended / expired / blocked regresijos. Testai naudoja tik TEMP SQLite / private storage ir fake users; vietinė development DB nenaudojama WAF fixture.

**Atlikta tikra Edge, ne vien HTTP testai:** visas katalogas → cart → TEN / USD10 → 93.60 EUR ir 120.00 USD → unpaid → Paid → Library ZIP SHA-256 → limitas → reset request → du Admin unread markers / reply → approval / privati audit reason → customer notification → naujas ZIP. Atskirai bundle 10.01 → 9.01 EUR su coupon, 2 komponentų licencijos, API key once / cookie-only 401 / revoke, CSV Admin, tikslūs report 102.61 EUR / 120.00 USD agregatai. Home nėra currency, USD auto-submit, atmestas GBP switch, istorinis EUR nekinta. Desktop 1440×1000 / mobile 390×844, native select ArrowDown submit, Account Enter / ArrowDown, nėra overflow / JS klaidų. Screenshots peržiūrėti.

Pilnas script / artefaktai: `C:\Users\povil\AppData\Local\Temp\CreatorVault-block-c-browser-d0351eff64a545bebdf5c120b6eca3df`. Po paskutinio key filtrų UI papildymo atskiras native mobile / keyboard check `FINAL_API_FILTER_UI_OK`, vardas / Active / Revoked, Enter, no overflow / JS errors: `C:\Users\povil\AppData\Local\Temp\CreatorVault-c-final-ui-d5c6a3dec0a249eca66f57fbe0630135`. Tik po jo pataisytas tuščio filtruoto sąrašo tekstas, papildomai build / 3 API tests; layout ir logika nepasikeitė. Visi savo localhost serveriai sustabdyti. Pirmas browser helper neteisingai tikėjosi GBP po teisingai atmesto switch; helper pataisytas, pilnas scenarijus pakartotas nuo naujos DB. CLI sandbox EventLog Access denied įveiktas oficialiu require_escalated mechanizmu; OS saugumas nekeistas.

## Schema, duomenys ir procedūros incidentas

Dvi **naujos** migracijos: `20261208193720_AddApiKeys`, `20261208194634_AddDemoAndBundles`. Tik naujos lentelės / indeksai ir nullable OrderItems kopijų stulpeliai; senų business rows UPDATE / DELETE nėra. Ankstesnės taikytos migracijos neperrašytos, private ZIP / DataProtection raktai neliesti. Tik paties šio vykdymo nauja, tuščia ir dar netaikyta AddDemoSeedMarker migracija pašalinta prieš sukuriant teisingą AddDemoAndBundles.

**Mano vykdymo klaida:** relevant server nebuvimas patikrintas ir PID 23608 sustabdytas build pradžioje, tačiau prieš C migraciją Python backup turėjo neteisingą dvigubą Web kelią. Backup nepavyko, o shell vis tiek paleido sekančią EF komandą. Todėl negalima teigti, kad šios C migracijos pritaikytos po naujos patikrintos prieš-C kopijos — jos jau pritaikytos. Naudotojas apie tai informuotas darbo metu. Atgalinės migracijos / restore / realių duomenų perrašymo nedariau.

Iškart sukurta patikrinta **po-migravimo** SQLite backup API kopija: `%TEMP%\LicenseManager.Practice-backups\after-block-c-20261208T195054Z.db`. 33 business lentelių source / copy eilučių ir stulpelių SHA-256 sutampa, integrity_check ir foreign_key_check OK. Tai ne prieš-C palyginimas. Ankstesnė prieš-UX kopija yra senesnis istorinis atkūrimo taškas, ne šio pavedimo before kopija. Nėra įrodymo palyginti būtent visų dabartinių prieš-C eilučių hash; papildomų schema-only pakeitimų poveikis senoms eilutėms pagrįstas migracijų SQL. Pridėtas atskiras `tools/backup-database.py`, pats niekada nekviečiantis EF; jo tikras veikimas patikrintas izoliuoto demo kopijoje. README migraciją ir backup nurodo atskiromis komandomis, tik po exit 0.

## Tikri endpointai ir plano skirtumai

`actual-endpoints.csv` eksportuotas iš IActionDescriptorCollectionProvider: **52 GET, 62 POST, 1 HEAD, 3 Home ANY = 118**. CSV turi controller/action, rolę / scope policy / authentication scheme / CSRF. API validate POST vienintelė sąmoninga API header autentifikavimo CSRF išimtis. Public API catalog be rakto. Admin paveldėta rolė tikrinama testu. Identity Razor Pages, static assets ir MVC conventional alternatyvos neskaičiuojamos kaip atskiros šimtų funkcijų eilutės.

`python tools/compare-endpoints.py`: **92 suplanuotos funkcijos turi atitikmenis**, o ne visi 92 literal route yra identiški. 4 išsaugoti seniau veikę MVC adresai:

| Plane | Realus kelias |
|---|---|
| GET /orders/{orderId:int} | GET /Orders/Details/{id} |
| POST /orders/{orderId:int}/simulate-payment | POST /Orders/Pay/{id} |
| POST /orders/{orderId:int}/cancel | POST /Orders/Cancel/{id} |
| GET /licenses/{licenseId:int} | GET /Licenses/Details/{id} |

Likę skirtumai — raidžių casing ir parametro vardai. Tai dokumentuotas route mapping, ne nauji dubliuoti alias endpointai. CSV `endpoint-comparison.csv` turi visus 92 individualius rezultatus; literal planas paliktas planu. `additional-endpoints.json` atskiria 26 papildomus įrašus: bundles 10; Home ANY 3; HEAD 1; esamus UX activity / currency / cart clear / choices / customer create / review detail / Admin download history / coupon form GET / single-product checkout veiksmus. Functional missing: 0 pagal šį inventorių. Inventoriaus atitikmuo pats savaime nėra UI / verslo testavimo įrodymas — tam atskiros patikros aukščiau.

## C# metodika ir faktinė apimtis

`dotnet run --project tools/Measure -- .` naudoja SDK Roslyn syntax trivia, ne `//` regex: string literal viduje esantys // nėra pašalinami. Physical iš File.ReadAllLines; NonEmpty prieš comments; Code po tikrų komentarų išvalymo išlaikant eilučių ribas. Atskirai grynos { } ; eilutės. Ne C# Razor / CSS / JS į skaičių nepatenka. bin / obj / .git / tools ignoruojami; Tests / Migrations / snapshot / console pateikiami atskirai, į tikslą neįtraukti.

| Grupė (visi failai, dar prieš konservatyvias išimtis) | Failai | Physical | Nonempty | Code | Be brace-only |
|---|---:|---:|---:|---:|---:|
| Core | 19 | 623 | 557 | 543 | 397 |
| Web | 87 | 3991 | 3679 | 3635 | 2872 |
| Tests | 25 | 2497 | 2323 | 2283 | 1914 |
| Migrations | 35 | 18658 | 14336 | 14246 | 13240 |
| Console | 1 | 128 | 111 | 109 | 65 |

Įtraukti 101 Core / Web failas, 4514 physical, 4144 nonempty, 4087 code. Konservatyviai išimti 3 Identity account adapteriai (77 code), senas CheckoutViewModel (8 code) ir MVC ErrorViewModel template (6 code). Žinomi tik suderinamumui / tests / console palikti GetCheckoutAsync / CreateOrderAsync interface+implementation bei License ID constructor dar atima 34 code. Tai nėra automatinis visos programos dinaminės aprėpties įrodymas; konkrečios išimtys aiškiai įrašytos tool ir JSON.

**Aktyvus konservatyvus rezultatas: 4053 code, 3178 be brace-only. 5001 tikslas nepasiektas, trūksta 948 net ir skaičiuojant naudojamas DTO / formų validacijos eilutes.** Jokių skliaustų dauginimo, tuščių paslaugų ar nenaudojamų property tam nepridėta. DTO/form/record syntax dalis 414 code jau yra šių grupių viduje, jos antrą kartą nesumuoti.

| Pagrindinis failo vaidmuo | Failai | Used code | Used be brace-only |
|---|---:|---:|---:|
| Composition | 1 | 128 | 116 |
| Domain | 19 | 522 | 384 |
| HTTP adapters | 30 | 826 | 644 |
| Persistence | 2 | 214 | 192 |
| Services | 34 | 2001 | 1566 |
| UI models / DTO | 15 | 362 | 276 |

Jei vertinimui absoliučiai būtina 5001, dabartinė versija šio kriterijaus neatitinka net po viso numatyto rinkinių modulio. Prasmingi **būsimo atskiro pavedimo**, ne šio C neišspręstų suplanuotų endpointų pavyzdžiai: audituojamas API key rotation su seno rakto pereinamuoju galiojimu ir revoke-all; dieninės per-currency ataskaitų laiko eilutės ir atskiras ribotas order-row eksportas; rinkinio turimų komponentų perspėjimas klientui ir aiški upgrade kainodaros politika. Jų taisyklės turi būti sutartos, o ne išgalvotos tik LOC ribai. Esamų planuotų taisyklių nepakeičiau tokiais papildymais.

<details>
<summary>Core / Web matavimas per failą (pilna mašininė išvestis code-metrics.json)</summary>

| Failas | Physical | Nonempty | Code | Compatibility | Used code | Used be brace-only |
|---|---:|---:|---:|---:|---:|---:|
| LicenseManager.Core/ApiKey.cs | 13 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Core/AuditEntry.cs | 20 | 20 | 20 | 0 | 20 | 16 |
| LicenseManager.Core/Bundle.cs | 29 | 29 | 29 | 0 | 29 | 21 |
| LicenseManager.Core/Category.cs | 7 | 7 | 7 | 0 | 7 | 5 |
| LicenseManager.Core/Commerce.cs | 48 | 45 | 45 | 0 | 45 | 35 |
| LicenseManager.Core/DemoSeedRun.cs | 5 | 5 | 5 | 0 | 5 | 3 |
| LicenseManager.Core/DownloadAttempt.cs | 18 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Core/DownloadTicket.cs | 13 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Core/License.cs | 148 | 121 | 115 | 21 | 94 | 62 |
| LicenseManager.Core/LicensePlan.cs | 9 | 9 | 9 | 0 | 9 | 7 |
| LicenseManager.Core/Notification.cs | 11 | 11 | 11 | 0 | 11 | 9 |
| LicenseManager.Core/Order.cs | 92 | 75 | 72 | 0 | 72 | 48 |
| LicenseManager.Core/OrderItem.cs | 61 | 53 | 49 | 0 | 49 | 37 |
| LicenseManager.Core/OrderPaymentStatus.cs | 6 | 6 | 6 | 0 | 6 | 4 |
| LicenseManager.Core/Product.cs | 63 | 54 | 54 | 0 | 54 | 36 |
| LicenseManager.Core/ProductRelease.cs | 17 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Core/Review.cs | 17 | 17 | 17 | 0 | 17 | 15 |
| LicenseManager.Core/StorefrontUx.cs | 15 | 15 | 14 | 0 | 14 | 10 |
| LicenseManager.Core/Support.cs | 31 | 31 | 31 | 0 | 31 | 27 |
| LicenseManager.Web/Areas/Admin/Controllers/ActivityController.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Areas/Admin/Controllers/AdminController.cs | 24 | 22 | 22 | 0 | 22 | 18 |
| LicenseManager.Web/Areas/Admin/Controllers/AuditController.cs | 18 | 16 | 16 | 0 | 16 | 12 |
| LicenseManager.Web/Areas/Admin/Controllers/BundlesController.cs | 30 | 29 | 29 | 0 | 29 | 25 |
| LicenseManager.Web/Areas/Admin/Controllers/CategoriesController.cs | 18 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Web/Areas/Admin/Controllers/CouponsController.cs | 37 | 35 | 35 | 0 | 35 | 27 |
| LicenseManager.Web/Areas/Admin/Controllers/CustomersController.cs | 20 | 18 | 18 | 0 | 18 | 14 |
| LicenseManager.Web/Areas/Admin/Controllers/DownloadsController.cs | 11 | 9 | 9 | 0 | 9 | 7 |
| LicenseManager.Web/Areas/Admin/Controllers/LicensePlansController.cs | 14 | 12 | 12 | 0 | 12 | 10 |
| LicenseManager.Web/Areas/Admin/Controllers/LicensesController.cs | 36 | 34 | 34 | 0 | 34 | 26 |
| LicenseManager.Web/Areas/Admin/Controllers/OptionsController.cs | 16 | 14 | 14 | 0 | 14 | 10 |
| LicenseManager.Web/Areas/Admin/Controllers/ProductsController.cs | 52 | 48 | 48 | 0 | 48 | 36 |
| LicenseManager.Web/Areas/Admin/Controllers/ReleasesController.cs | 50 | 47 | 47 | 0 | 47 | 35 |
| LicenseManager.Web/Areas/Admin/Controllers/ReportsController.cs | 21 | 20 | 20 | 0 | 20 | 16 |
| LicenseManager.Web/Areas/Admin/Controllers/ReviewsController.cs | 16 | 14 | 14 | 0 | 14 | 12 |
| LicenseManager.Web/Areas/Admin/Controllers/SupportController.cs | 24 | 22 | 22 | 0 | 22 | 18 |
| LicenseManager.Web/Areas/Identity/Pages/Account/Login.cshtml.cs | 32 | 30 | 30 | 0 | 30 | 24 |
| LicenseManager.Web/Areas/Identity/Pages/Account/Logout.cshtml.cs | 14 | 12 | 12 | 0 | 12 | 8 |
| LicenseManager.Web/Areas/Identity/Pages/Account/Register.cshtml.cs | 37 | 35 | 35 | 0 | 35 | 27 |
| LicenseManager.Web/Controllers/ApiKeysController.cs | 26 | 24 | 24 | 0 | 24 | 19 |
| LicenseManager.Web/Controllers/BundlesController.cs | 24 | 23 | 23 | 0 | 23 | 19 |
| LicenseManager.Web/Controllers/CartController.cs | 66 | 64 | 64 | 0 | 64 | 50 |
| LicenseManager.Web/Controllers/CurrencyController.cs | 23 | 21 | 21 | 0 | 21 | 15 |
| LicenseManager.Web/Controllers/DownloadsController.cs | 42 | 40 | 40 | 0 | 40 | 34 |
| LicenseManager.Web/Controllers/HomeController.cs | 24 | 20 | 20 | 0 | 20 | 12 |
| LicenseManager.Web/Controllers/IntegrationController.cs | 27 | 25 | 25 | 0 | 25 | 21 |
| LicenseManager.Web/Controllers/LicensesController.cs | 30 | 27 | 27 | 0 | 27 | 21 |
| LicenseManager.Web/Controllers/NotificationsController.cs | 18 | 16 | 16 | 0 | 16 | 14 |
| LicenseManager.Web/Controllers/OrdersController.cs | 89 | 79 | 79 | 0 | 79 | 59 |
| LicenseManager.Web/Controllers/ProductsController.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Controllers/ReleasesController.cs | 16 | 14 | 14 | 0 | 14 | 10 |
| LicenseManager.Web/Controllers/ReviewsController.cs | 33 | 31 | 31 | 0 | 31 | 25 |
| LicenseManager.Web/Controllers/SupportController.cs | 54 | 52 | 52 | 0 | 52 | 39 |
| LicenseManager.Web/Data/AdminSetup.cs | 61 | 49 | 47 | 0 | 47 | 33 |
| LicenseManager.Web/Data/AppDbContext.cs | 195 | 179 | 167 | 0 | 167 | 159 |
| LicenseManager.Web/Models/ErrorViewModel.cs | 8 | 6 | 6 | 0 | 6 | 4 |
| LicenseManager.Web/Program.cs | 160 | 136 | 128 | 0 | 128 | 116 |
| LicenseManager.Web/Services/AccountAccess.cs | 41 | 39 | 38 | 0 | 38 | 26 |
| LicenseManager.Web/Services/AdminActivityService.cs | 29 | 27 | 26 | 0 | 26 | 22 |
| LicenseManager.Web/Services/ApiKeyAuthentication.cs | 31 | 29 | 29 | 0 | 29 | 23 |
| LicenseManager.Web/Services/ApiKeyService.cs | 66 | 64 | 64 | 0 | 64 | 49 |
| LicenseManager.Web/Services/AuditReader.cs | 19 | 17 | 17 | 0 | 17 | 13 |
| LicenseManager.Web/Services/AuditService.cs | 23 | 20 | 19 | 0 | 19 | 13 |
| LicenseManager.Web/Services/BundleService.cs | 104 | 102 | 101 | 0 | 101 | 80 |
| LicenseManager.Web/Services/CartService.cs | 61 | 59 | 59 | 0 | 59 | 47 |
| LicenseManager.Web/Services/CatalogService.cs | 29 | 26 | 26 | 0 | 26 | 20 |
| LicenseManager.Web/Services/CategoryService.cs | 36 | 33 | 33 | 0 | 33 | 27 |
| LicenseManager.Web/Services/CheckoutReviewService.cs | 24 | 22 | 22 | 0 | 22 | 16 |
| LicenseManager.Web/Services/CouponService.cs | 121 | 117 | 117 | 0 | 117 | 95 |
| LicenseManager.Web/Services/CurrencyCatalog.cs | 36 | 33 | 33 | 0 | 33 | 23 |
| LicenseManager.Web/Services/CurrencySelection.cs | 17 | 15 | 15 | 0 | 15 | 11 |
| LicenseManager.Web/Services/CustomerService.cs | 76 | 72 | 72 | 0 | 72 | 58 |
| LicenseManager.Web/Services/DemoSeedService.cs | 84 | 82 | 80 | 0 | 80 | 68 |
| LicenseManager.Web/Services/DownloadEligibility.cs | 17 | 15 | 15 | 0 | 15 | 11 |
| LicenseManager.Web/Services/DownloadService.cs | 128 | 119 | 117 | 0 | 117 | 97 |
| LicenseManager.Web/Services/IntegrationService.cs | 48 | 46 | 46 | 0 | 46 | 34 |
| LicenseManager.Web/Services/IPurchaseService.cs | 23 | 15 | 14 | 2 | 12 | 10 |
| LicenseManager.Web/Services/LibraryService.cs | 52 | 48 | 47 | 0 | 47 | 35 |
| LicenseManager.Web/Services/LicenseAdminService.cs | 104 | 102 | 101 | 0 | 101 | 79 |
| LicenseManager.Web/Services/LicensePlanService.cs | 41 | 39 | 39 | 0 | 39 | 29 |
| LicenseManager.Web/Services/LocalFileStorage.cs | 95 | 87 | 87 | 0 | 87 | 65 |
| LicenseManager.Web/Services/NamedChoicesService.cs | 18 | 16 | 15 | 0 | 15 | 13 |
| LicenseManager.Web/Services/NotificationService.cs | 48 | 45 | 43 | 0 | 43 | 33 |
| LicenseManager.Web/Services/PricingService.cs | 54 | 51 | 51 | 0 | 51 | 41 |
| LicenseManager.Web/Services/ProductAdminService.cs | 99 | 90 | 90 | 0 | 90 | 68 |
| LicenseManager.Web/Services/PurchaseOutcome.cs | 14 | 13 | 13 | 0 | 13 | 11 |
| LicenseManager.Web/Services/PurchaseService.cs | 260 | 234 | 231 | 11 | 220 | 175 |
| LicenseManager.Web/Services/ReleaseService.cs | 81 | 77 | 77 | 0 | 77 | 57 |
| LicenseManager.Web/Services/ReportService.cs | 87 | 84 | 83 | 0 | 83 | 67 |
| LicenseManager.Web/Services/ReviewService.cs | 65 | 63 | 63 | 0 | 63 | 49 |
| LicenseManager.Web/Services/SupportService.cs | 133 | 131 | 131 | 0 | 131 | 101 |
| LicenseManager.Web/ViewModels/AdminActivityModels.cs | 4 | 4 | 4 | 0 | 4 | 4 |
| LicenseManager.Web/ViewModels/AdminLists.cs | 25 | 21 | 21 | 0 | 21 | 15 |
| LicenseManager.Web/ViewModels/CatalogModels.cs | 32 | 27 | 27 | 0 | 27 | 19 |
| LicenseManager.Web/ViewModels/CheckoutViewModel.cs | 9 | 9 | 8 | 0 | 8 | 6 |
| LicenseManager.Web/ViewModels/CouponModels.cs | 34 | 32 | 32 | 0 | 32 | 30 |
| LicenseManager.Web/ViewModels/CreateProductViewModel.cs | 24 | 23 | 23 | 0 | 23 | 19 |
| LicenseManager.Web/ViewModels/DownloadModels.cs | 45 | 41 | 41 | 0 | 41 | 29 |
| LicenseManager.Web/ViewModels/LicenseAdminModels.cs | 56 | 54 | 54 | 0 | 54 | 38 |
| LicenseManager.Web/ViewModels/MyLicenseViewModel.cs | 25 | 19 | 18 | 0 | 18 | 16 |
| LicenseManager.Web/ViewModels/OrderDetailsViewModel.cs | 34 | 26 | 24 | 0 | 24 | 20 |
| LicenseManager.Web/ViewModels/PurchaseListsViewModel.cs | 25 | 22 | 22 | 0 | 22 | 16 |
| LicenseManager.Web/ViewModels/ReleaseModels.cs | 35 | 29 | 29 | 0 | 29 | 21 |
| LicenseManager.Web/ViewModels/ReviewModels.cs | 21 | 19 | 19 | 0 | 19 | 13 |
| LicenseManager.Web/ViewModels/ShoppingModels.cs | 6 | 4 | 4 | 0 | 4 | 4 |
| LicenseManager.Web/ViewModels/SupportModels.cs | 39 | 36 | 36 | 0 | 36 | 26 |
| LicenseManager.Web/ViewModels/UiLabels.cs | 9 | 8 | 8 | 0 | 8 | 6 |

Included=false išimtys JSON; ši lentelė rodo ir tuos failus, todėl visų lentelės Used code aklai nesumuoti į tikslą.

</details>

## Neatlikta / ribos

- 5001 LOC kriterijus nepasiektas. Backup-before-C procedūra nesilaikyta, incidentas ir po-migravimo patikra aprašyti, nevadinami sėkminga before kopija.
- Nevykdyti production / proxy / multi-instance / apkrovos bandymai ar jūsų tikrų paskyrų rankinė peržiūra. Visi browser / test naudotojai fiktyvūs. HTTPS deploy / tikri payment / SMTP / offline DRM nepridėti.
- API rate limiting vieno proceso, fiksuotas langas; visos konfigūruojamos valiutos šiuo metu precision 2. Reports neturi grafiko; realios lentelės / CSV pilnos pagal aprašytą filtrų semantiką, top 100 nėra pilnas order-row eksportas.
- Perdavimų skaičius neįrodo pilno failo gavimo. Demo ZIP tik tekstiniai pavyzdžiai; įprastas Admin upload lieka Draft iki sąmoningo Publish.

## Naudotojo rankinė peržiūra (siūloma, ne priskirta atlikti jums)

Paleiskite `dotnet run --project .\LicenseManager.Web --launch-profile https`; įprastas adresas `https://localhost:7001`. Serveris, kuris prieš darbą laikė Web exe užrakintą, sustabdytas; testiniai serveriai irgi sustabdyti. Izoliuoto demo komandos / paskyros / 7 minučių eiga — DEMO.md.

1. `https://localhost:7001/` — currency select nėra. `/Products` pasirinkite USD: be Set currency paspaudimo rodomos Admin suvestos USD kainos arba Unavailable in USD. `/products/1` ir `/cart` ta pati valiuta; jei konkrečiam produktui kitos kainos trūksta, cart switch atmetamas su priežastimi.
2. `/cart` → coupon → `/checkout` → **Create unpaid order** → tikrame gautame `/Orders/Details/{id}` **Complete simulated payment** → `/Licenses` **Download ZIP**. Kainos / currency sutampa, failas tik Published, viewing nevalgo quota. Išnaudojus quota request reset → `/support/{id}`, Admin `/admin/support` → detail → Approve reset → kliento `/notifications` → Library → ZIP.
3. `/settings/api-keys` → Create API key, pasirinkite permissions / lifetime; secret parodytas vieną kartą. Grįžus Name / Status filtrai, Revoke. Naudokite integration.http tik savo laikinais raktais; be Authorization header 401, be scope 403, revoke / expiry 401. Secret nesidalinkite ekrane.
4. Admin `/admin/dashboard` → `/admin/reports`: UTC From / To exclusive, vardinis produktas / status, **Export CSV**. Palyginkite EUR ir USD atskiras sumas. Kito kliento / be Admin prisijungimo export neprieinamas.
5. Admin `/admin/bundles/create`: pasirinkite 2 produktus ir EUR / USD kainas, Save; `/bundles` → detail → Add bundle to cart. To paties produkto individualus add atmetamas. Apmokėkite; kiekvienas komponentas Library. Admin `/admin/bundles/{id}/edit` naujos kainos nekeičia seno order.
6. 390 px langas: Toggle navigation, Tab / Enter / ArrowDown Account / currency, Library Download ZIP, naujos formos / reports be horizontalaus puslapio perpildymo. UI English, UTC label ten, kur rodomi timestamp; date picker vaizdas gali sekti naršyklės / OS locale.

Siūlomas commit: **Sutvarkyti valiutos pasirinkimą ir įgyvendinti C bloko funkcijas**.
