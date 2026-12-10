## 2 darbas – blokų grandinės simuliacija v0.2

`BlockchainSimulation` naudoja .NET 9. Iš repozitorijos šaknies:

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
- Bazinėje v0.2 versijoje kiekvienas ratas vykdomas nuosekliai nuo kandidato Nr. 1 iki Nr. 5. Šioje šakoje vykdymas lygiagretus. Pirmame rate kiekvienam skiriama iki `InitialCandidateAttempts = 256` bandymų. Jei sprendimo nėra, kito rato biudžetas dvigubinamas pagal `CandidateBudgetMultiplier = 2`. Kandidato Nr. `k` nonce yra `k - 1 + 5 × ankstesni to kandidato bandymai`, todėl ratai tęsiasi nuo dar nebandytų reikšmių, net jei sutampa kelių kandidatų antraštės.
- Laimi pirmas šia tvarka rastas PoW. Sudėtingumas `Difficulty = 3` išlaikomas visuose ratuose. `MaxMiningAttempts = 1000000` yra bendra visų kandidatų bandymų riba **vienam aukščiui**. Ją pasiekus be sprendimo sustojama. Konsolėje kiekvienam kandidatui rodomi jo bandymai ir paieškos trukmė.
- Penki kandidatai imituoja konkurenciją viename procese, kuriame viena programa valdo atranką, fondą, kasimą ir priėmimą. P2P konsensusui reikėtų nepriklausomų mazgų, blokų apsikeitimo ir taisyklių, pagal kurias mazgai pasirenka grandinę gavę konkuruojančius blokus.

## Testai

Po kompiliavimo iš repozitorijos šaknies paleisk xUnit testus. Išsami išvestis parodys kiekvieno atvejo pavadinimą, o pabaigoje bus bendra suvestinė.

```powershell
dotnet test Blockchain.slnx -c Release --no-build --logger "console;verbosity=detailed"
```

Kiekvienas testas paruošia mažą situaciją, paleidžia tikrinamą programos dalį ir palygina gautą rezultatą su laukiamu. Pavyzdžiui, `Assert.Equal` palygina dvi reikšmes, o `Assert.Throws` patikrina, ar programa atmetė netinkamus duomenis mesdama laukiamą klaidą. Vienas testas su keliais `[InlineData]` įrašais terminale rodomas kaip keli atskiri atvejai.

| Atvejis | Ką patikrina testas |
| --- | --- |
| [Merkle medis](BlockchainSimulation.Tests/MerkleTreeTests.cs) | Šaknis sutampa su tikėtina naudojant 1, 2, 3 ir 5 mokėjimus. Pakeitus mokėjimo turinį ar sukeitus du lapus, šaknis pasikeičia. Tuščiam medžiui tikimasi klaidos, nes tuščias pradinis blokas tvarkomas atskirai. |
| [Pradinis ir nepilnas paskutinis blokas](BlockchainSimulation.Tests/BlockchainServiceTests.cs) | Du kartus sukurtas tuščias `genesis` turi tą pačią maišą. Kai fonde yra trys mokėjimai, o bloke telpa du, iškasami blokai su dviem ir vienu mokėjimu. Kiekvienas patvirtinamas vieną kartą, lėšų suma nekinta. |
| [Mokėjimų ir bloko atmetimas](BlockchainSimulation.Tests/BlockchainServiceTests.cs) | Atmetami, pavyzdžiui, nežinomas gavėjas, neteisingas ID, neigiama ar nulinė suma, dublikatas, jau patvirtinto mokėjimo pakartojimas, neteisinga antraštė ar netinkamas PoW. Po atmetimo grandinė, balansai ir fondas turi sutapti su būsena prieš bandymą. |
| [Kandidatų kasimas](BlockchainSimulation.Tests/BlockchainServiceTests.cs) | Visi penki kandidatai remiasi tuo pačiu ankstesniu bloku. Atranka ir kasimas nekeičia patvirtintos būsenos, ją pakeičia tik laimėjusio bloko priėmimas. Pasibaigus ratui be sprendimo, `nonce` seka tęsiama ir laikomasi bendros bandymų ribos. |

### Du pavyzdžiai atsiskaitymui

1. **`CalculatesRootFromOrderedDecodedIds` su trimis mokėjimais.** Turime ID A, B ir C. Dekoduoti A ir B baitai sujungiami ir maišomi. C neturi poros, todėl jungiami C ir C baitai. Iš dviejų gautų maišų apskaičiuojama laukta šaknis. Testas ją palygina su tuo, ką grąžina `CalculateRoot`.
2. **`RejectsCombinedOverspendAndDoesNotConfirmFirstPayment`.** Siuntėjas turi 100, o bloke yra du jo mokėjimai po 70 ir 60. Patikros kopijoje po pirmo lieka 30, todėl antro įvykdyti nepavyksta. Testas tikrina, kad visas blokas atmestas, pradinis balansas liko 100, o fondas ir grandinė nepasikeitė.

2026-12-10 pakartotinai paleidus testus iš `ff60321` darbo kopijos, praėjo **30 iš 30**.

## Patikrintas paleidimas

2026-12-10, Release, .NET SDK 10.0.401 ir .NET 9.0.20. Build praėjo su 0 įspėjimų ir 0 klaidų. Rankiniu režimu patvirtintas 14 vienetų mokėjimas, siuntėjo balansas sumažėjo nuo 114 iki 100, o gavėjo padidėjo nuo 152 iki 166.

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

2 darbo v0.1 atskaita yra `task-2-v0.1` (`97f45bd`). Šio leidimo žyma `task-2-v0.2` skirta v0.3 palyginimui.

## Papildymas – lygiagretus kasimas

Šioje šakoje rankinis meniu ir automatinė simuliacija visada kasa lygiagrečiai. Rankiniame meniu kasimą paleidžia punktas **5**. Komandos iš repozitorijos šaknies:

```powershell
dotnet run --project BlockchainSimulation -c Release
dotnet run --project BlockchainSimulation -c Release -- --simulate
dotnet run --project BlockchainSimulation -c Release -- --compare-mining
```

[Kasimo kode](BlockchainSimulation/Services/BlockchainService.cs) `MineCandidates` valdo ratus. `MineRound` paskirsto bandymų porcijas ir paleidžia iki penkių kandidatų per `Parallel.For`. Pirmame rate kiekvienas gauna iki 256 bandymų. Jei sprendimo nėra, kito rato porcija dvigubėja ir kiekvienas kandidatas tęsia savo `nonce` seką. Paskirstant paskutinį ratą laikomasi 1 000 000 bendros bandymų ribos.

Pirmas tinkamą maišą radęs vykdytojas užfiksuoja laimėtoją su `lock` ir per `CancellationTokenSource` praneša kitiems, kad jie gali sustoti. Kiekvienas vykdytojas keičia tik savo kandidatą. Kai visi baigia, `MineNextBlock` laimėtoją perduoda `AcceptBlock`. Tik sėkmingai patikrinus bloką atnaujinama grandinė, balansai ir fondas. Lygiagretaus kasimo suvestinėje bendras laikas yra realiai praėjęs laikas, o kandidato laikas rodomas atskirai.

### Našumas ir teisingumas

`--compare-mining` yra atskiras matavimas su sintetinėmis antraštėmis. Jis abiem režimams pateikia tas pačias penkių kandidatų antraštes ir **100 000 bandymų**. Matavimui naudojamas sudėtingumas 64, kad abu režimai atliktų visą darbą. Palyginamos kiekvieno kandidato galutinės maišos, po vieno apšilimo atliekami penki matavimai, o režimų tvarka kaitaliojama. Laikas matuojamas vienodai abiem režimams ir apima ratų valdymą bei lygiagrečių vykdytojų planavimą.

2026-12-10, Windows x64, Ryzen 9 9900X, .NET 9, Release:

| Kasimo režimas | Vidurkis, ms | Min.–maks., ms |
| --- | ---: | ---: |
| Nuoseklus | 110,311 | 109,242–112,077 |
| Lygiagretus | 38,944 | 38,506–39,662 |

Tą patį bandymų kiekį lygiagretus režimas šiame matavime atliko **apie 2,83 karto greičiau**. Tai fiksuoto darbo matavimas. Įprastoje simuliacijoje kandidatai gali rasti sprendimą skirtingu momentu ir laimėtojo mokėjimai gali skirtis.

Praėjo **30 xUnit testų**. Lygiagrečiam kasimui patikrinta, kad laimėtojas tik vienas, iki jo priėmimo būsena nesikeičia, o pasibaigus ratui tęsiamos `nonce` sekos ir neviršijama bendra riba. Rankiniame režime lygiagrečiai iškastas ir patvirtintas vienas mokėjimas. Pilname bandyme lygiagrečiai įtraukti **9 965** mokėjimai, **35** liko laukti. Atmestų mokėjimų nebuvo, o bendra lėšų suma liko **490 215 732**.
