# Projekto užbaigimas trimis didelėmis Codex užduotimis

**2026-12-14 papildymas:** stale moderation / licencijų renewals / CSV grants / lifecycle reminders ir sąlyginė API key rotation įgyvendinti pagal atskirą naudotojo pavedimą. Dabartiniai skaičiai5004 kvalifikuojamos eilutės/3934 be brace-only,154/154, 141 runtime; senesni 4053 / 118 yra istorija. English UI ir currency / ownership / atomic taisyklės išlieka. Aktualu STATUS / FINAL_REPORT.

**Naujausias 2026-12-08 pavedimas:** autorizuotas visas C blokas po currency UI pataisos. Visa svetainė tebėra English (en-GB / UTC); senesni kalbos / „C nepradėti“ nurodymai šiam pavedimui nebetaikomi. API, Reports, Development demo ir sąlyginiai bundles įgyvendinti; faktinės patikros / LOC tikslo trūkumas ir migravimo procedūros ribotumas — STATUS / FINAL_REPORT, o ne senų promptų planiniai skaičiai.

**2026-12-08 valiutų ir UX taisyklė prieš C:** palaikomos EUR / USD / GBP yra atskiros administratoriaus kainos, ne EUR pervadinimas ar FX. Currencies:Supported konfigūracija ir CurrencyCatalog / PricingService yra autoritetingi; dabartinė precision=2. Product.Price yra tik istorinis / suderinamumo EUR laukas; kitoms valiutoms naudoti ProductPrice ir bendrą servisą. Order.Currency ir pinigų / plano kopijos yra istorinės. Būsimi API turi grąžinti ISO valiutą ir aiškius minor units / precision, o trūkstamą kainą skirti nuo 0. Reports / dashboard / CSV privalo grupuoti pagal užsakymo valiutą (įskaitant istorines); skirtingų valiutų nesumuoti ir nekonvertuoti automatiškai. API kūrimas / ataskaitos tebėra C apimtis, ši užduotis jų nepradeda. Admin unread per administrator, checkout review ir reset vidinių / kliento žinučių taisyklės D022–D024 privalomos vėlesniems pakeitimams.

**Naujausia naudotojo instrukcija:** prieš B bloką atnaujinti CreatorVault UI ir My Library. Visa nauja bei esama UI anglų kalba (en-GB, UTC), saugomo naudotojų turinio neversti. Dokumentacija ir ataskaitos lietuviškai. Ši taisyklė turi pirmenybę prieš istorinius kalbos reikalavimus; Atskiras 2026-12-08 pavedimas autorizavo B bloką; jis įgyvendintas, C nepradėti be atskiros užduoties.

Šis dokumentas sujungia senus promptus 2–17 į tris užduotis. Detalūs funkciniai reikalavimai lieka `docs/CODEX_PLANAS.md`, o endpointų planas – `docs/planned-endpoints.csv`.

Pradinė būsena pagal naudotojo patikrą: promptas 1 baigtas, atlikti pirkimo, licencijų, svetimo užsakymo, pakartotinio mokėjimo ir atšaukimo bandymai. Prieš A išsaugoti šią būseną commit ir turėti DB atsarginę kopiją. Jei vietinis kodas jau pažengęs toliau, remtis tikra būsena, nedaryti veikiančio etapo iš naujo.

## Techninės teisės

Leisti keisti projekto failus, paleisti terminalo komandas, .NET build / test, vietinį serverį, localhost HTTP ir prieinamus naršyklės testus. Paketų atkūrimui ir testinių naršyklių diegimui gali reikėti tinklo / papildomo įrankio patvirtinimo. Promptuose išreikštas leidimas nepakeičia Codex nustatymų ir negali apeiti platformos ar kompiuterio politikos.

Įprasto workspace-write ir automatinio patvirtinimų vertinimo gali pakakti daugeliui veiksmų; automatinis vertinimas negarantuoja kiekvienos komandos patvirtinimo. Visos sistemos neribotas Full Access nėra būtina šio plano sąlyga. Testai turi naudoti laikiną SQLite ir failų saugyklą; tikrą DB migruoti po nuoseklios atsarginės kopijos. Jokio esamos bazės / DataProtection raktų trynimo, saugumo išjungimo, force-push ar automatinio merge.

## A – pagrindinė platforma ir tikras failų atsisiuntimas


```text
Tęsk šį esamą .NET projektą. Promptas 1 baigtas ir patikrintas. Dabar vienu pavedimu įgyvendink visą BLOKĄ A: seno plano promptus 2, 3, 4, 5, 6 ir 7, nepraleidžiant jų detalių reikalavimų.

Pirmiausia perskaityk AGENTS.md, docs/CODEX_PLANAS.md, docs/planned-endpoints.csv, STATUS, DECISIONS ir actual-endpoints. Patikrink Git būseną ir dabartinį kodą. Išsaugok mano pakeitimus ir veikiančias funkcijas. Jei kažkas jau įgyvendinta, patikrink ir panaudok.

Šiuo pavedimu leidžiu visus bloko vidinius etapus atlikti savarankiškai, po vieną, be atskiro mano „tęsk“. AGENTS.md aktyvaus etapo taisyklę pritaikyk šiam A blokui: keli seni promptai dabar yra vienos užduoties vidiniai etapai. Išsaugok visas kitas taisykles ir saugumo / duomenų apsaugą. Užduotis yra įgyvendinti, ne tik parašyti planą.

Apimtis pagal seną planą:
- CreatorVault tamsus MVC/Razor UI ir vieninga vieša, kliento bei Admin navigacija.
- Auditas, prijungtas prie realių administratoriaus veiksmų.
- Katalogas, kategorijos, paieška, filtrai, puslapiavimas, redagavimas ir archyvavimas.
- Tikras privatus ZIP įkėlimas, ProductRelease versijos, SHA-256 ir paskelbimas.
- Licencijų planai, galiojimas, Admin suspend / activate / reset / limit / expiry / bulk / grant su auditu.
- Tikras kontroliuojamas atsisiuntimas per savininkui susietą vienkartinį bilietą, atominę kvotą ir užklausų istoriją.

Leidžiu keisti šio projekto kodą, pridėti pagrįstai reikalingas priklausomybes, paleisti dotnet restore/build/test, kurti ir stabdyti savo vietinius testinius serverius, localhost HTTP ir prieinamus naršyklės testus. Testavimui naudok laikinas SQLite bazes, failų katalogus ir netikrus naudotojus. Vietinei esamai DB gali kurti ir pritaikyti naujas migracijas po patikrintos nuoseklios atsarginės kopijos; duomenų ir senų migracijų netrink. Už projekto ribų kurk tik tam reikalingą atsarginę kopiją / privačią saugyklą / laikinus testų failus. Jei aplinkos leidimai to neleidžia, naudok oficialų leidimo užklausimo mechanizmą; promptas nėra techninių ribojimų apėjimas.

Po kiekvieno vidinio etapo paleisk build ir aktualius prasmingus testus, sutvarkyk klaidas, atnaujink STATUS bei actual-endpoints ir tęsk kitą vidinį etapą. SQLite nepriklausomais DbContext patikrink paskutinio download limito konkurenciją ir bilieto pakartojimą. Išlaikyk pirkimo, savininko, CSRF ir mokėjimo pakartojimo regresijas. Failų perdavimo pradžios nevadink patvirtintu pilnu atsisiuntimu.

Nuolat atnaujink docs/AUTONOMOUS_PROGRESS.md: užbaigta, aktyvus žingsnis, kitas žingsnis, pakeistos schemos ir atliktos / neatliktos patikros. Šis failas skirtas tęsti po nutrūkimo; neįrašyk paslapčių ar tikrų raktų.

Nesustok vien todėl, kad užbaigtas vienas senas promptas. Stok dėl iš tiesų trūkstamos esminės informacijos, techninės kliūties ar vykdymo ribos ir tiksliai užrašyk likusį darbą. Nenutylėk neįgyvendintų dalių. Nenaikink testų / teisių tikrinimų dėl sėkmingos ataskaitos. Be mano atskiro nurodymo necommitink, nepushink, nemergink ir nepublikuok.

Blokas baigtas, kai klientas po pirkimo gauna realų privatų ZIP, limitas veikia ir atmetimas registruojamas, Admin gali jį audituotai valdyti, o visi A puslapiai pasiekiami per sutvarkytą UI. Pabaigoje pateik realius patikrų rezultatus, trumpą mano naršyklės patikrą, likusius ribotumus ir siūlomą lietuvišką commit pavadinimą.
```

## B – prekyba ir klientų aptarnavimas

Pateikti užbaigus ir išsaugojus A:

```text
Tęsk esamą projektą: BLOKAS A užbaigtas. Vienu pavedimu įgyvendink visą BLOKĄ B – seno docs/CODEX_PLANAS.md promptus 8, 9, 10, 11, 12 ir 13 su visomis jų taisyklėmis ir UI.

Perskaityk AGENTS.md, detalų planą, endpointų CSV, STATUS, DECISIONS ir AUTONOMOUS_PROGRESS. Patikrink vietinį Git diff ir kodą. Šis pavedimas yra leidimas savarankiškai pereiti visus B vidinius etapus be mano patvirtinimo po kiekvieno seno prompto. AGENTS aktyvaus etapo apimtį pakeisk į B bloką, nepanaikindamas kitų apsaugų. Užbaigtų A funkcijų nedaryk iš naujo.

Įgyvendink:
1. DB saugomą krepšelį keliems produktams, bendrą PricingService, patikimą pinigų saugojimą / apvalinimą, kainų ir taisyklių kopijas užsakyme bei checkout pakartojimų apsaugą.
2. Procentinius / fiksuotus kuponus su galiojimu ir panaudojimo ribomis; panaudojimą sunaudok kartu su mokėjimu. Lygiagrečios paskutinio panaudojimo užklausos negali viršyti limito.
3. Admin klientų paiešką, informaciją, blokavimą ir roles. Blokavimas galioja esamoms sesijoms / privačioms operacijoms, o paskutinis aktyvus Admin negali būti pašalintas.
4. Kliento ir Admin pagalbos pokalbius bei DownloadReset prašymus. Patvirtinimas ir skaitiklio reset atominiai, vienas prašymas nenurašomas / neatstatomas pakartotinai.
5. Tikrus DB vidinius pranešimus, savininko kontrolę, perskaitymo būsenas ir pasikartojimų apsaugą. Pranešimas neturi sukelti ankstyvo dalinio verslo transakcijos commit.
6. Tik pirkėjams leidžiamus atsiliepimus, savų redagavimą / pašalinimą ir Admin moderavimą. Viešas vidurkis tik iš patvirtintų atsiliepimų.

Leidžiu reikalingus projekto pakeitimus, pagrįstas priklausomybes, dotnet restore/build/test, localhost serverius, HTTP ir prieinamus naršyklės testus. Naudok atskirus testinius duomenis ir laikiną SQLite. Naujas migracijas vietinei bazei taikyk po nuoseklios atsarginės kopijos, neištrindamas jos duomenų. Techninių leidimų prašyk įprastu mechanizmu tik kai jų iš tiesų reikia. Nekeisk OS saugumo ir netrink DataProtection raktų.

Kiekvieną funkciją prijunk prie veikiančio CreatorVault UI ir bendro audito. Po kiekvieno vidinio etapo build, aktualūs testai, dokumentų ir tikrų endpointų atnaujinimas; tada savarankiškai tęsk. Ypač patikrink kainos klastojimą, svetimus ID, pakartojimus ir kupono / reset konkurenciją. Testų nelaikyk pagrindinio C# kiekio dalimi.

AUTONOMOUS_PROGRESS nuolat fiksuok tikrą pažangą ir kitą veiksmą. Nesustok po vieno seno prompto ar vien parašęs planą. Kliūtį dokumentuok tiksliai; nevadink nepaleistos patikros sėkminga. Be atskiro nurodymo necommitink, nepushink ir nemergink.

Pabaigoje patikrink kelių produktų pirkimą su kuponu, visų licencijų išdavimą, privatų atsisiuntimą, pagalbos / reset procesą, pranešimą ir atsiliepimo moderavimą. Pateik patikrų rezultatus, trumpą mano naršyklės patikrą ir lietuvišką commit pavadinimą.
```

## C – API, ataskaitos, galutinis UI ir apimties patikra

Pateikti užbaigus ir išsaugojus B:

```text
Tęsk esamą projektą. Užbaik visą BLOKĄ C – seno docs/CODEX_PLANAS.md promptus 14, 15, 16 ir 17 – ir ištaisyk bendro scenarijaus spragas. Tai savarankiškas viso bloko pavedimas, ne vien planavimo užduotis. Nereikia mano „tęsk“ po vidinių etapų.

Perskaityk AGENTS, visą detalų planą, STATUS, DECISIONS, AUTONOMOUS_PROGRESS ir endpointų inventorius. Patikrink dabartinį kodą; A ir B funkcijas panaudok bei patikrink. AGENTS aktyvaus etapo apimtį pritaikyk C blokui, išsaugodamas likusias taisykles.

Įgyvendink pagal detalų planą:
- API raktų kūrimą, vienkartinį paslapties parodymą, hash saugojimą, scopes, galiojimą / revoke ir autentifikavimo schemą.
- Tikrą integracijų API katalogui ir tik rakto savininko užsakymams / licencijoms / licencijos patikrai; ribotą puslapiavimą ir rate limiting. Jokio svetimų duomenų atskleidimo ar antros verslo taisyklių implementacijos.
- Admin dashboard, audito peržiūrą, filtruojamas ataskaitas ir CSV eksportą su teisingomis sumomis, vienodais filtrais ir saugiu formatavimu. Duomenys iš DB, imituotos pajamos aiškiai pažymėtos.
- Idempotentinį Development demo seed, netikrus naudotojus, mažus tikrus demo ZIP, saugų konfigūravimą ir atkuriamą paleidimą naujoje DB.
- Galutinį visų puslapių CreatorVault UI: mobilų vaizdą, fokusą / kontrastą, validaciją, tuščias būsenas ir veikiančius veiksmus. Login / register ir Admin puslapiai turi derėti prie bendro dizaino, bet nekopijuok visų Identity puslapių vien dėl eilučių.
- README, DEMO ir FINAL_REPORT su tikrais rezultatais ir ribomis.

Leidžiu projekto pakeitimus, pagrįstas priklausomybes, build/test, localhost procesus, HTTP ir prieinamus naršyklės testus. Testinei infrastruktūrai naudok laikinas bazes / failus. Vietinę tikrą DB migruok tik po nuoseklios atsarginės kopijos. Nepublikuok, nepushink, nemergink, netrink realių duomenų / senų migracijų / raktų ir nekeisk OS saugumo. Jei trūksta techninio leidimo, kreipkis per įprastą leidimų mechanizmą.

Po vidinių etapų tikrink ir taisyk regresijas, savarankiškai tęsk. Nuolat atnaujink AUTONOMOUS_PROGRESS ir STATUS. Galutinis end-to-end scenarijus: katalogas -> krepšelis -> kuponas -> imituotas mokėjimas -> licencijos -> tikras failas -> limito atmetimas -> reset prašymas -> Admin patvirtinimas -> naujas leidimas. Antras klientas neturi pirmojo duomenų. API ir Admin apsaugos turi būti tikrinamos tiesioginėmis HTTP užklausomis, ne vien paslėptais mygtukais.

Sukurk atkuriamą realaus C# ir tikrų endpointų matavimą. Į C# tikslą įtrauk tik naudojamą Core/Web kodą: be testų, migracijų / snapshot, generated / scaffolding, tools, konsolės, Razor/HTML/CSS/JS, komentarų ir tuščių eilučių. Pateik failų / modulių skaičius ir metodiką. Endpointus imk iš realios programos, palygink su 92 punktų planu ir įvardyk neatitikimus; neskelbk planuojamų endpointų kaip įgyvendintų.

Tikslas daugiau nei 5000 prasmingų naudojamų C# eilučių. Jei trūksta dėl praleistų reikalavimų, juos užbaik. Jei visas planas veikia ir vis tiek trūksta, šiuo pavedimu leidžiu įgyvendinti detaliame plane aprašytą produktų rinkinių modulį su visu UI, tikslia kainodara, licencijomis ir testais. Nedidink kodo kopijavimu, nenaudojamomis klasėmis ar bereikalingu išskaidymu. Jei riba nepasiekta, pateik tikrą skaičių ir neužmaskuok spragos.

Užbaik realiu build, visa testų patikra ir prieinamomis UI patikromis. Jei naršyklės testavimo priemonės neprieinamos, aiškiai atskirk atliktus HTTP / testų patikrinimus nuo mano likusios rankinės UI patikros. Pateik tikrą galutinę būseną, trumpą demonstravimo instrukciją ir commit pavadinimą. Pažymėk neužbaigtą darbą, jeigu jį sustabdė reali kliūtis / vykdymo riba.
```

## Trumpas tęstinumo promptas, jei vykdymas nutrūko

Tai atsarginis tęsinys, o ne planuota ketvirta funkcijų užduotis. Nereikia jo siųsti, kol Codex dirba.

```text
Tęsk anksčiau pavestą aktyvų A / B / C bloką nuo pirmo neužbaigto punkto. Pirmiausia perskaityk AGENTS.md, docs/AUTONOMOUS_PROGRESS.md ir docs/STATUS.md bei patikrink tikrus failus ir Git diff. Nepradėk iš naujo ir neprašyk leidimo kiekvienam jau pavestam vidiniam etapui. Toliau įgyvendink, testuok, taisyk ir atnaujink pažangą iki viso aktyvaus bloko pabaigos. Techninių / naudojimo ribų neapeik; jei jos trukdo, nurodyk tikrą kliūtį ir išsaugok tikslų tęstinumo tašką.
```

Oficialus leidimų pagrindas: https://learn.chatgpt.com/docs/agent-approvals-security ir https://learn.chatgpt.com/docs/developer-settings?surface=ide (peržiūrėta 2026-12-07). Trijų blokų suskirstymas yra šio projekto darbo organizavimo pasiūlymas, ne garantija apie agento vieno vykdymo trukmę ar pažymį.
