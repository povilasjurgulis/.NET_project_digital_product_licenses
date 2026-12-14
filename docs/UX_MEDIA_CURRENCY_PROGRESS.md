# Product-media Revision pataisa — baigta

## 2026-12-14 — product-media Revision duomenų pataisa

Patvirtinta priežastis: AddPublicMediaAndExchangePricing pridėjo MediaRevision su tuščiu default ir tik seed1–3 backfill; development produktai4–7 liko tušti,7length0. GET/Razor teisingai perduodavo tikrą tuščią DB reikšmę, todėl MVC Required atmesdavo POST. Nauji Product jau turi nonempty initializer "initial"; tai atskirai patikrinta realiu Admin create service / media GET.

Nauja **20261214141738_BackfillProductMediaRevisions** – tik SQL data repair, be schema rebuild: null/empty/all .NET whitespace → random32hex token, valid/padded nonempty token nekeičiami. Down negrąžina netinkamų reikšmių. Sena taikyta migracija, Product model initializer ir concurrency token neperrašyti. MediaForm.Revision Required padaryta explicit; jokių GET/POST automatinio token keitimo fallback. Stale POST išlaiko submitted token ir reikalauja refresh.

Build0 errors/warnings; focused MediaRevisionMigrationTests + PublicMediaTests **15/15**, visas rinkinys **195/195**,0skipped (+3). Naujas testas kuria7pre-media schema, įrodo originalų blank, taiko fix ir atveria tikrą Identity Admin MVC page, iš hidden form skaito revision, multipart cover PNG ir gallery GIF upload sėkmingi; stale/missing revisions atmetami, stale hidden token nekeičiamas, failų/rows nedaugėja. Nullable SQLite testas tikrina actual migration SQL su null ir visais .NET whitespace; valid byte-for-byte tokens ir pakartotas update0changes. Naujo produkto tikra forma rodo persisted nonempty token. Testai tik TEMP DB/storage ir esami fixtures.

Development serveris sustabdytas (17804/3008); atskira backup komanda exit0 **%TEMP%/LicenseManager.Practice-backups/verified-20261214T141725070225Z.db**, integrity/FK/all-table signatures OK. Dar kartą sulyginta DB prieš taikymą. Migracija pritaikyta; po jos pasikeitė tik4–7invalid MediaRevision, visi kiti duomenys45business lentelėse ir visi valid tokens sutampa su backup. Product media/ZIP failai neliesti. Pending model changes nėra. Po patikros atstatytas originalus HTTPS serveris https://localhost:7001 / http://localhost:5232; jo įprastas FX worker po paleidimo atnaujino rate cache/audit. Jokių užklausų su development cover/GIF upload testavimui nedaryta.

Rankinė patikra: https://localhost:7001/admin/products/7/media → Ctrl+F5 → Media purpose Cover image +PNG/JPEG/WebP,title/alt → Save media; tada Product preview gallery +GIF,title/alt → Save media. Abu sėkmingi. Dviejuose tabuose atverti tą patį puslapį, A išsaugoti, B pateikti seną formą: "Product media changed. Refresh and review it again."; refreshB leidžia pateikti naują versiją. Prieš pataisą atvertą blank-token tab būtina perkrauti. Commit/push neatlikti; ankstesni currency/CSS ir dokumentų pakeitimai išsaugoti.

---

# Naujausias pataisymas — baigtas

## 2026-12-14 — Automatic EUR Lietuvoje ir pasirinkiklio rodyklė

Pataisytas en-GB naršyklės Lietuvoje scenarijus: Automatic pirmiau naudoja naršyklės regioninės IANA laiko juostos užuominą (Europe/Vilnius → EUR), po to ankstesnį locale fallback. Svetainės kalba lieka English. Rankinis pasirinkimas ir populated cart currency neperrašomi. Užuomina siunčiama į esamą CSRF POST /currency su detectOnly, išsaugoma HttpOnly cookie; jokio geolocation / išorinio IP serviso ar DB schemos pakeitimo. Pasirinkiklis turi atskirą vietą rodyklei ir pakankamą min-width.

Build 0 errors/warnings; visas rinkinys **192/192**, 0 skipped (+8). Native Edge **CURRENCY_REGION_ARROW_OK**: en-GB + Europe/Vilnius, logged-in cart0, rankinis GBP/Automatic EUR, London/New York, nėra reload loop / JS errors, tekstas/rodyklė/focus telpa1440/1024/768/390px. Screenshots peržiūrėti; laikinas serveris sustabdytas. User veikiantis serveris nestabdytas, build/test output naudoti TEMP; kad C# pakeitimai įsigaliotų, jį reikia perpaleisti. Esama DB/private files neliesti. Roslyn **5485 /4325**,124files; endpointai tie patys152. Commit/push/merge neatlikti.

---

# UX / media / currency pavedimo pažanga

**Dabartinė būsena: baigta.** Galutinis build0/0,184/184,0skipped; Roslyn5470/4313 (+466/+379),152runtime actions. Development migration su verified backup ir41old-table hash patikra baigta. English UI / private ZIP / purchase/renewal protections išliko. Kitas žingsnis – naudotojo peržiūra; commit/push/merge neatlikti. Ankstesnės tarpinės pastabos žemiau yra vykdymo istorija.

2026-12-14. Pradinis Git švarus, SDK10.0.401. AGENTS.md ir istorinių planų nėra; taikoma nauja naudotojo užduotis, seni FX / simulation / cover draudimai nebetaikomi. Pradinis build0/0,154/154 (matavimas vykdomas). Frankfurter v2 ECB dokumentacija perskaityta; realus anoniminis serverio request sėkmingas: 2026-12-11 EUR→USD1.082 / GBP0.83505. Tai tik formatų patikra, ne į DB įrašytas kursas. Tests naudoti fake HTTP / controlled time.

Aktyvu: wording / optional compatibility / responsive filters; toliau bendras cached FX resolver / modes / snapshots / preference → media storage/validation/UI → searchable selector → tests / browser → verified before-backup / additive migrations → final docs/metrics. Esamos DB ir private ZIP kol kas neliesti. Nauji SkiaSharp (MIT) ir TagLibSharp (LGPL) decoder/parser paketai atkuriami per oficialų leidimą, jokio paid hosting / transcoding. Commit/push/merge nedaryti.

2026-12-14: shared rate snapshot / price modes / persistent preferences / media store and controlled endpoints / gallery / selectors implemented. New additive migration generated and reviewed (old values preserved; compatibility default only). Existing development DB still untouched. Regression 154/154; new currency/media 25/25 after fixing Windows GIF file-handle replacement and accepting valid WebM with unspecified duration. New offline GIF/MP4/WebM fixtures generated locally. Next: focused UX/migration checks, native Edge, full suite, verified DB backup before apply, docs/metrics.

2026-12-14 baigta: visi1–10 reikalavimai integruoti. Build0/0;184/184,0skipped (+30). Roslyn5470 /4313,124files (+466/+379 nuo5004/3934);152runtime (71GET77POST1HEAD3ANY). Tikras Edge main+extra19checks OK, galutinis TEMP CreatorVault-media-fx-e8e4ca6c9d5c499d9f71006150669b2a, screenshots peržiūrėti, serveriai sustabdyti. Native fallback/keyboard/failure/noresults, mediaGIF/MP4/WebM/range/cover/reorder, manual→Auto, totals/history/renewals/ZIP hash ir390pxstatus patikrinti. RealECBformatrequest atskirai sėkmingas; tests fakeHTTP/time. Backup verified-20261214T132034783218Z.db atskiru exit0, tada AddPublicMediaAndExchangePricing;41senosbusiness lentelės hash identiški, integrity/FK OK, pendingmodel false. README/STATUS/DECISIONS/FINAL_REPORT/DEMO/actual inventory/metrics atnaujinti. Aktyvaus neužbaigto žingsnio nėra; kitas naudotojo peržiūra. Neatlikta: Safari/Firefox/fiziniai telefonai/production load/ilgas scheduled worker laukimas/crash orphan sweeper; be video transcoding ir real payments. Commit/push/merge neatlikti.

Galutinis patikslinimas: Purchase/Renewal Create transakcijoje RevalidateQuoteAsync paima naujausią DB rates set po ankstyvo request preload; atskiri contexts testuose refresh tarp preload/creation privalo grąžinti naują review. Galutinis Roslyn5470/4313 (+466/+379); visas rinkinys po šio pataisymo pakartotas:184/184,0skipped, build0/0.
