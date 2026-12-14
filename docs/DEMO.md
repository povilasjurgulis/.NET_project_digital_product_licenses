# Naujausia UX / medijos / FX demonstracija

Naudoti esamas testines paskyras arba žemiau aprašytą naują TEMP seed; niekada neperkurti development DB. Dabartinė patikra184/184,5467/4310,152endpointai. Pirkimas techniškai imituotas; UI nerodo akademinio demo/simulation notice. Žemiau senesnių etapų rezultatai yra istorija.

1. `http://localhost:5232/admin/exchange-rates` → Refresh ECB rates; tada `/admin/products` → Edit, EUR base, USD Automatic, GBP Manual/Unavailable, optional compatibility blank → Save. Manual override ir zero/free skiriasi nuo Unavailable. Existing data missing automatiškai neįjungiami.
2. `/admin/products/{id}/media`: Cover image JPEG/PNG/WebP10MB → draft → Edit / publish → Save. Product detail `/products/{id}` keičiasi tik paskelbus. General Edit → description nekeičia cover. Remove atstato default.
3. Gallery image/GIF20MB/MP4/WebM100MB, metadata/title/alt/caption, Publish; Move up/down. Public Product preview: keyboard tabs, GIF Play/Stop static reduced motion, video controls/seek, thumbnail Video; draft public404/Admin preview only.
4. `/admin/reports`, `/admin/coupons/create` Specific product, `/admin/licenses/grant`: vienas search selector, vardas, Enter/Escape; Report tik po Apply, optional All products. `/admin/license-lifecycle?Status=expiring30` ties390px pilnas statusas.
5. `/Products` locale/explicit currency/Automatic; Add to cart, coupon apply/remove → `/checkout` → Place order → `/Orders/Details/{id}` Unpaid → Confirm purchase → Confirmed. Currency/total sutampa; pakeistas rate/price nekeičia jau sukurto order. Pasikeitusi suma iki Place order prašo review.
6. `/Licenses` cover, Remaining downloads info control, Download ZIP; po to `/licenses/{licenseId}/renew` currency/eligible offers ir ta pati FX logika. `/admin/licenses/{id}` Limit turi pakeisti tik tą licenciją, ne planą ar kitą klientą.

Pilni tikslūs https7001 adresai ir ribotumai `FINAL_REPORT.md`. Tests fake HTTP/time; atskiras real provider request sėkmingas. Edge desktop/tablet390px, playback/seeking/native fallback patikrinti; Safari/Firefox/fiziniai telefonai nebandyti.

---

# Atkuriama CreatorVault demonstracija

## Licencijų valdymo demonstracija (2026-12-14)

Naudokite žemiau aprašytą naują TEMP demo arba savo testines paskyras, UI English. Seed v1 nekoreguoja jau sukurtų įrašų ir automatiškai neprideda renewal offers; juos aiškiai sukuria Admin.

1. `http://localhost:5232/admin/renewal-offers/create`: Name, demo planas,30 dienų / +2 perdavimo pradžios, 10.01 EUR / 12.03 USD, reason, Save. Originalus planas gali būti archived for new purchases — offer valdomas atskirai.
2. Alex `/Licenses` pasirinkite savo licenciją → Renew / add downloads → review esamą/naują expiry / limit / usedcount / currency. Place order, tada Confirm purchase. Key nepasikeičia, nėra dar vienos license; `/licenses/{id}/renewals` įrašas sufilters. Pirmam exhausted demo license po mokėjimo ZIP vėl leidžiamas. Nepainiokite renewal su reset: renewal prideda limitą už atskirą order, reset atstato count per support.
3. Admin `/admin/license-imports/sample` sample, pakeiskite email į `demo-alex@creatorvault.example.test`, Product ID paimkite iš `/admin/products` (naujame seed DB ID gali nebūti1). Blank overrides=planas, validity_days 0 = No expiry. Upload → preview vardai / errors / ownership. Jei sąmoningai dar viena licencija, allowExisting; Confirm all grants. Batch history/details nėra sales.
4. `/admin/license-lifecycle` filtras ir Run reminder check. Demonstracijai Admin licencijos expiryUTC nustatykite į5 dienas; kliento Notifications naujas reminder. Renewal arba Admin expiry į tolimesnę datą seną pažymi Superseded/read. Worker nebūtina įjungti demo; algoritmas riboms testuojamas TimeProvider.
5. Dvi sesijos: Admin atidaro `/admin/reviews/{id}` tekstąA, Alex `/products/{id}` redaguoja įB, Admin senasApprove → clearstale warning ir Pending. Tik reopenB / naujasRevision leidžiaApprove/Reject.
6. APIkeys Create, Rotate, 15 min. sumažinant scopes, secret parodytas vieną kartą; abu headerkeys per overlap, po jo senas raktas nebegalioja. Revoke all checkbox atšaukia abu. Keys neįrašyti į demo failus ar logus.
7. Reports rodo Purchase / Renewal ISO grupes, grant neprideda pajamų. Parodykite154/154 ir Roslyn5004 kvalifikuojamos eilutės /3934 be brace-only; Tai +951 pagal pradinę 4053 eilučių metodiką, ne5000 algoritmų. Mobile, 390 px / Tab / Enter / ArrowDown.

Native Edge scenarijai atlikti suTEMP irfakeusers, ne su jūsų tikrais duomenimis; detalės FINAL_REPORT.


UI visur English. Žemiau lietuviški paaiškinimai nėra UI lokalizacijos reikalavimas. Demo naudoja mažus vietoje sukurtus tekstinius ZIP, ne komercinius failus.

## Izoliuotas paruošimas (PowerShell, repo šaknis)

Naują TEMP katalogą išlaikykite tiek, kiek reikia demo. Jokio esamos DB trynimo ar slaptažodžių perrašymo. Nuolatiniam slaptažodžiui naudokite User Secrets (`dotnet user-secrets set "Demo:Password" "<pasirinkite savo>" --project LicenseManager.Web`), pavyzdys nėra tikras credential. Toliau env generuoja slaptažodį tik šiam procesui ir jo neišveda:

```powershell
$demoRoot=Join-Path $env:TEMP ('CreatorVault-demo-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $demoRoot | Out-Null
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Database__Path=Join-Path $demoRoot 'demo.db'
$env:FileStorage__RootPath=Join-Path $demoRoot 'private'
$env:Demo__Password='Demo!'+[guid]::NewGuid().ToString('N')+'Aa1'
dotnet build .\LicenseManager.Web\LicenseManager.Web.csproj
Push-Location .\LicenseManager.Web
dotnet ef database update --no-build
Pop-Location
dotnet run --project .\LicenseManager.Web --no-build --no-launch-profile -- --seed-demo
```

Paskutinės komandos tikėkitės `Demo data created`, antras kartas `already exists; no changes made`. Seed pats migracijų netaiko. Production / Testing CLI atmetamas. Sutapus demo vardams be markerio transakcija nutraukiama; realių įrašų nepasiskolina.

Paleiskite toje pačioje PowerShell sesijoje:

```powershell
dotnet run --project .\LicenseManager.Web --no-build --no-launch-profile --urls http://localhost:5232
```

Prisijungimo vardai: `demo-admin@creatorvault.example.test`, `demo-alex@creatorvault.example.test`, `demo-sam@creatorvault.example.test`. Slaptažodis yra sesijos `Demo__Password`; naudokite saugų vietinį perdavimą / password manager, ne repo ar logą. Visos paskyros aiškiai fiktyvios. Seed sukurtas Standard demo planas su 2 transfer starts; pirmo Alex produkto limitas jau išnaudotas ir paruoštas reset prašymas. Vienas produktas tik Draft, pirmas turi dvi Published versijas. EUR / USD / GBP kainos atskiros.

Baigę serverį Ctrl+C, pašalinkite tik šios sesijos env kintamuosius; TEMP DB / ZIP galima palikti pakartojimui:

```powershell
Remove-Item Env:Database__Path,Env:FileStorage__RootPath,Env:Demo__Password
```

## Apie 7 minutes

1. **0:00–0:45 Store:** `http://localhost:5232/` neturi currency valdiklio; `/Products` pasirinkite USD — automatiškai perskaičiuoja. `/bundles` turi Motion duo demonstracinį rinkinį; Admin gali redaguoti / archyvuoti. `CurrencySelection`, `CurrencyCatalog`, `PricingService`.
2. **0:45–2:00 Pirkimas:** prisijunkite Alex, `/Products` pridėkite du prieinamus demo produktus, `/cart` pritaikykite `CV-DEMO20`; palyginkite sumas su `/checkout`. **Place order**, tada Order details **Confirm purchase**. Tik po Paid atsiranda licencijos. `PurchaseService`, `CouponService`, `Order`, `License`.
3. **2:00–3:00 Failas:** `/Licenses` **Download ZIP**; atverkite ZIP README.txt. Pakartokite iki limito, matykite trumpą atmetimo priežastį, `/downloads/history`. Tai transfer start, ne patvirtintas užbaigimas. `DownloadEligibility`, `DownloadService`, `LocalFileStorage`.
4. **3:00–4:00 Reset:** iš limito būsenos **Request download reset**, trumpas reason. Admin kitame naršyklės profilyje `/admin/support` badge, individualus detail, **Approve reset** su vidine priežastimi. Alex `/notifications` → prašymas Approved → **Go to My Library** → ZIP. Antras approve skaitiklio nebeatstato. `SupportService`, `LicenseAdminService`, `AdminActivityService`, `NotificationService`.
5. **4:00–5:00 Admin:** `/admin/dashboard` ir `/admin/reports` per-currency sumos, UTC filtras / CSV. `/admin/products` → produkto Releases: Draft aiškiai ne klientui; tik **Publish release** po ZIP patikros. `/admin/bundles/create`: vardiniai komponentai, atskiros kainos ir reason; pardavimas išsaugo kopijas. `ReportService`, `ReleaseService`, `BundleService`.
6. **5:00–6:00 Integracija:** Alex `/settings/api-keys` → **Create API key**, scopes, **Create key**, nukopijuokite saugiai vieną kartą. `.http` pavyzdžiu GET savo orders. Be header — 401; nepakankamas scope — 403; revoke — 401. Secret / pilno license key nesidalinkite ekrane. `ApiKeyService`, `ApiKeyAuthentication`, `IntegrationService`.
7. **6:00–7:00 Ribos:** Sam prisijungimas kitame profilyje neturi Alex order/license/request. 390 px mobile: menu su Enter / Tab, currency select, Library, API keys ir Reports. Parodykite testų rezultatą / realų LOC iš FINAL_REPORT; nepavadinkite nepasiektos 5001 ribos pasiekta.

## Tikslūs atmetimų patikrinimai

Nukopijuokite savo tikrą konkretaus demo objekto adresą, kitame profilyje bandykite tą patį `/Orders/Details/{id}`, `/Licenses/Details/{id}`, `/support/{id}`: svetimam objektui nėra prieigos, net Admin kliento puslapiuose neapeina savininko. Bilieto URL yra vienkartinė paslaptis — tik savo izoliuotame demo, ne loge. Replay / pay-pay / pay-cancel / dviejų nepriklausomų DbContext paskutinė kvota / missing file / owner / blocked / expiry automatizuoti Tests; produkcinių duomenų tam nekeiskite.
