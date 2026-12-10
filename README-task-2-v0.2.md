# 2 darbas · BlockchainSimulation v0.2

## Paleidimas

Reikia .NET 9 SDK arba suderinamo naujesnio SDK ir .NET 9 vykdymo aplinkos. Komandos iš repozitorijos šaknies:

```powershell
dotnet build Blockchain.slnx -c Release
dotnet test Blockchain.slnx -c Release --no-build
dotnet run --project BlockchainSimulation -c Release --no-build
dotnet run --project BlockchainSimulation -c Release --no-build -- --simulate
```

Rankiniame meniu `2` įtraukia mokėjimą į fondą, `3` įjungia DEBUG, `4` rodo fondą, o `5` paleidžia kasimą. Automatiniu režimu numatytasis `Seed = 42` ir `.NET Random` naudojami 1 000 sąskaitų, 10 000 mokėjimų bei kandidatų atrankai. Pradiniai balansai yra nuo 100 iki 1 000 000, mokėjimo suma nuo 1 iki 10 000. PoW rezultatai priklauso ir nuo antraštės Unix laiko, todėl tarp paleidimų gali skirtis laimėtojai, nonce, trukmė ir likusių mokėjimų skaičius.

Darbiniame kataloge `results/simulation/` perrašomi keturi JSON failai: `initial-accounts.json`, `generated-payments.json`, `rejected-payments.json` ir `remaining-payments.json`. Paskutiniuose dviejuose failuose prie mokėjimo nurodoma priežastis. Laikinai neįvykdomi mokėjimai lieka fonde ir atrenkami vėliau, jei pasikeičia balansai.

## Maiša ir bloko priėmimas

Toje pačioje repozitorijoje naudojama 1 darbo v0.2 maiša [`InputDistributorService.Compute`](Blockchain/Services/InputDistributorService.cs). Mokėjimo ID įvestis yra `sender|receiver|amount|sequence`, bloko maišos įvestis yra `prev_hash|timestamp|version|tx_root|nonce|difficulty`. Abu tekstai koduojami UTF-8, sveikieji skaičiai užrašomi dešimtainiu formatu nepriklausomai nuo lokalės.

Bloko formato versija yra 2. Merkle lapai yra mokėjimų ID ta pačia tvarka kaip bloke. Kiekvieną HEX ID dekoduojame į baitus. Tėvo maišai jungiame kairiojo, paskui dešiniojo vaiko baitus. Neporinį mazgą tame lygyje dubliuojame. Vieno mokėjimo šaknis yra jo ID. Fiksuoto genesis laiko žyma ir nonce yra 0, ankstesnė maiša sudaryta iš 64 nulių, o šaknis yra tuščios baitų sekos maiša. Genesis yra PoW išimtis.

Prieš priimant laimėtoją perskaičiuojamos mokėjimų ID, Merkle šaknis ir antraštės maiša. Patikrinama ankstesnė maiša, versija, nonce, sudėtingumas, PoW ir mokėjimų skaičius. Pakartotiniai ID ir eilės numeriai tikrinami bloke ir visoje patvirtintoje grandinėje. Mokėjimai paeiliui pritaikomi vienai patvirtintų balansų kopijai, tikrinant lėšas ir gavėjo balanso perpildymą. Po sėkmingos patikros blokas pridedamas prie grandinės, patvirtinami nauji balansai ir iš fondo pašalinami tik priimto bloko mokėjimai.

## Penki kandidatai

- Vienam aukščiui sudaromi penki kandidatai iš to paties fondo, nuo to paties `prev_hash` ir tos pačios laiko žymos. Kiekvienam atskirai sumaišoma mokėjimų eilė ir naudojama atskira balansų kopija. Kandidatas turi iki `MaxTransactionPerBlock = 100` mokėjimų. Skirtingi kandidatai gali įtraukti tuos pačius mokėjimus.
- Kiekvienas ratas vykdomas nuosekliai nuo kandidato Nr. 1 iki Nr. 5. Pirmame rate kiekvienam skiriama iki `InitialCandidateAttempts = 256` bandymų. Jei sprendimo nėra, kito rato biudžetas dvigubinamas pagal `CandidateBudgetMultiplier = 2`. Kandidato Nr. `k` nonce yra `k - 1 + 5 × ankstesni to kandidato bandymai`, todėl ratai tęsiasi nuo dar nebandytų reikšmių, net jei sutampa kelių kandidatų antraštės.
- Laimi pirmas šia tvarka rastas PoW. Sudėtingumas `Difficulty = 3` išlaikomas visuose ratuose. `MaxMiningAttempts = 1000000` yra bendra visų kandidatų bandymų riba **vienam aukščiui**. Ją pasiekus be sprendimo sustojama. Konsolėje kiekvienam kandidatui rodomi jo bandymai ir paieškos trukmė.
- Penki kandidatai imituoja konkurenciją viename procese, kuriame viena programa valdo atranką, fondą, kasimą ir priėmimą. P2P konsensusui reikėtų nepriklausomų mazgų, blokų apsikeitimo ir taisyklių, pagal kurias mazgai pasirenka grandinę gavę konkuruojančius blokus.

## Patikrintas paleidimas

2026-12-10, Release, .NET SDK 10.0.401 ir .NET 9.0.20. Build praėjo su 0 įspėjimų ir 0 klaidų. Visi 30 xUnit testų praėjo. Testai tikrina Merkle medį su 1, 2, 3 ir 5 lapais, turinio bei tvarkos pakeitimą, nepilną paskutinį bloką, klaidingus mokėjimus ir antraštes, būsenos išsaugojimą atmetus bloką, kandidatų izoliaciją ir nonce tęstinumą. Rankiniu režimu patvirtintas 14 vienetų mokėjimas, siuntėjo balansas sumažėjo nuo 114 iki 100, o gavėjo padidėjo nuo 152 iki 166.

Pirmo automatinio paleidimo bloko išvestis:

```text
Priimtas blokas #1
Patvirtinti mokejimai: 100
prev_hash: B5E6037C77615F6668C3B1CD664825ECA9C61799ED7D335FE26C0209744ACE1B
tx_root: 3763377842B0A44375D7FBDBB2DB1D270DC0099814411709FEAB9EC28EDB05B6
hash: 0003FBFC015C5C8ED7908F84B59829C618FC60276750BE93A9DE2B2FC013FAD2
difficulty: 3
nonce: 1695
Kasimo bandymai: 1364
Kasimo laikas: 6.443 ms
Laimejes kandidatas: 1
Kandidatas #1: 100 mokejimu, 340 bandymu, 1.891 ms
Kandidatas #2: 100 mokejimu, 256 bandymu, 1.135 ms
Kandidatas #3: 100 mokejimu, 256 bandymu, 1.142 ms
Kandidatas #4: 100 mokejimu, 256 bandymu, 1.137 ms
Kandidatas #5: 100 mokejimu, 256 bandymu, 1.137 ms
```

| Rodiklis | Rezultatas |
| --- | ---: |
| Sugeneruotos sąskaitos | 1 000 |
| Sugeneruoti mokėjimai | 10 000 |
| Įtraukti / atmesti / likę mokėjimai | 9 965 / 0 / 35 |
| Iškasti blokai | 100 |
| Mokėjimai paskutiniame bloke | 65 |
| Pradinė ir galutinė lėšų suma | 490 215 732 |
| Bendras kasimo bandymų skaičius | 427 742 |
| Laimėjimai pagal kandidato numerį (1–5) | 31 / 20 / 25 / 14 / 10 |
| Bendra trukmė | 1,495 s |

Balansai liko neneigiami. Simuliacija sustojo, kai neliko įvykdomų mokėjimų. Visų 35 likusių mokėjimų siuntėjams trūko lėšų.

2 darbo v0.1 atskaita yra `task-2-v0.1` (`97f45bd`). Šio leidimo žyma `task-2-v0.2` skirta v0.3 palyginimui. v0.2 įgyvendinimui ir patikrai naudotas Codex.
