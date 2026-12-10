## 2 darbas – v0.3 patobulinimai su DI

Palyginimo atskaita yra `task-2-v0.2` (`a4b846e`). V0.3 toliau naudoja tą pačią 1 darbo maišos funkciją ir tą patį bloko formatą. Rankinio meniu bei `--simulate` paleidimo komandos pateiktos aukščiau.

### Kas pakeista

| Kryptis | Pakeitimas ir patikra |
| --- | --- |
| [Merkle medis](BlockchainSimulation/Helpers/MerkleTree.cs) | Lapų ir tėvų maišos laikomos viename baitų masyve. Dviejų vaikų baitai kopijuojami į pakartotinai naudojamą buferį. Tėvo maiša įrašoma atgal į lygio masyvą. HEX naudojamas įvedant lapus ir išvedant šaknį. Patikrintos šaknys su 1, 2, 3 ir 5 lapais, pakeistu turiniu ar tvarka ir netinkamo ilgio ar ne HEX įvestimi. |
| [Kasimo antraštė](BlockchainSimulation/Helpers/MiningHeader.cs) | Vienos bandymų porcijos pradžioje paruošiamos nekintančios antraštės dalys. Per bandymą įrašomi tik dešimtainio `nonce` baitai. Kiekvienam skaitmenų ilgiui panaudojamas jau paruoštas buferis. Priimant bloką antraštės maiša perskaičiuojama iš viso teksto. Testas palygina abi formas ties skaitmenų ilgio ribomis ir grįžus prie anksčiau naudoto trumpesnio ilgio. |
| [Maišos išvestis](BlockchainSimulation/Helpers/Hashing.cs) | 1 darbo funkcijos aštuoni žodžiai įrašomi į tuos pačius 32 baitus, pirmiausia rašant reikšmingiausią baitą. To reikia Merkle vidiniams mazgams. Testas patikrina, kad HEX užrašas sutampa su ankstesniu kiekvieno žodžio formatavimu per `X8`. |

### Teisingumo rezultatai

V0.2 žymoje praėjo **30 iš 30** testų. V0.3 praėjo tie patys 30 ir 5 papildomi atvejai, iš viso **35 iš 35**. `dotnet build Blockchain.slnx -c Release` praėjo su 0 klaidų ir 0 įspėjimų.

Kontroliuojamai simuliacijai abiem versijoms naudojamas tas pats seed 42, 1 000 sąskaitų, 10 000 mokėjimų, sudėtingumas 3 ir fiksuotas laikas `1760000000 + bloko aukštis`. Abiejose versijose sutapo visi blokų hash, galutiniai balansai ir likusių mokėjimų ID ta pačia eilės tvarka.

| Kontroliuojamas rezultatas | v0.2 | v0.3 |
| --- | ---: | ---: |
| Iškasti blokai | 100 | 100 |
| Įtraukti / atmesti / likę mokėjimai | 9 961 / 0 / 39 | 9 961 / 0 / 39 |
| Kasimo bandymų skaičius | 482 571 | 482 571 |
| Pradinė ir galutinė lėšų suma | 490 215 732 | 490 215 732 |

Įprasto `--simulate` paleidimo pradinių sąskaitų ir sugeneruotų mokėjimų JSON abiem versijoms sutapo baitas į baitą. V0.2 įtraukė 9 965 mokėjimus į 101 bloką, liko 35, trukmė 1,188 s. V0.3 įtraukė 9 967 į 100 blokų, liko 33, trukmė 1,189 s. Abiem atvejais atmestų mokėjimų skaičius buvo 0, lėšų suma liko 490 215 732 ir visi balansai buvo neneigiami. Įprasto paleidimo laiko žymos kinta, todėl gali pasikeisti kandidatų laimėtojai ir blokų turinys. Šių dviejų įprastų paleidimų trukmė beveik vienoda.

### Našumo palyginimas

2026-12-10, Windows x64, Ryzen 9 9900X, SDK 10.0.401, .NET 9.0.20, Release. Kiekvienai operacijai ir versijai atliktas vienas apšilimas bei penki matavimai. Konsolės išvestis rašoma po matavimo. Paskirstyti baitai matuojami darbo gijoje, o laikas pateiktas kaip vidurkis ir min.–maks. intervalas.

| Darbas per matavimą | v0.2 laikas, ms | v0.3 laikas, ms | v0.2 paskirstyta baitų | v0.3 paskirstyta baitų |
| --- | ---: | ---: | ---: | ---: |
| 3 000 Merkle medžių po 100 lapų | 165,812 (162,165–167,254) | 113,724 (103,265–125,792) | 243 912 040 | 27 528 040 |
| 100 000 kasimo bandymų su fiksuotomis antraštėmis | 109,526 (103,633–116,897) | 78,302 (73,635–80,098) | 116 086 368 | 20 844 688 |

Šiame bandyme Merkle skaičiavimo vidurkis sumažėjo **31,4 %**, o kasimo – **28,5 %**. Paskirstytų baitų kiekis sumažėjo atitinkamai **88,7 %** ir **82,0 %**. Kasimo dalyje naudojamas sudėtingumas 64, kad abu paleidimai atliktų tą patį bandymų skaičių. Abi versijos gavo tą pačią Merkle šaknį ir tas pačias paskutinių nonce antraščių maišas. Kadangi maišos išvedimo pakeitimas bendras abiem operacijoms, lentelė parodo bendrą kiekvienos operacijos pokytį.

### Kaip pakartoti palyginimą

[Matavimo programa](BlockchainSimulation.Benchmarks/Program.cs) išveda penkių matavimų laiką, paskirstytus baitus ir rezultatų pirštų atspaudus. Iš repozitorijos šaknies galima išskleisti v0.2 žymą į naują laikiną katalogą ir paleisti tą pačią programą su abiem versijomis.

```powershell
$comparison = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString())
New-Item $comparison -ItemType Directory | Out-Null
$archive = Join-Path $comparison 'v02.zip'
$baseline = Join-Path $comparison 'baseline'
git archive --format=zip --output=$archive task-2-v0.2
Expand-Archive -LiteralPath $archive -DestinationPath $baseline
$baselineProject = Join-Path $baseline 'BlockchainSimulation/BlockchainSimulation.csproj'

dotnet run --project BlockchainSimulation.Benchmarks -c Release --artifacts-path (Join-Path $comparison 'before') "-p:SimulationProject=$baselineProject"
dotnet run --project BlockchainSimulation.Benchmarks -c Release --artifacts-path (Join-Path $comparison 'after')
```

### DI naudojimas

Naudotas **OpenAI Codex** 2026-12-10. Užklausa – peržiūrėti v0.2, įgyvendinti bent du patobulinimus, palyginti abi versijas ir dokumentuoti rezultatus. Codex pasiūlė Merkle medį laikyti baitais ir kasant pakartotinai naudoti antraštės buferius; abu pakeitimai priimti po testų ir vienodų įvesčių palyginimo. Paprastas tekstinis antraštės perskaičiavimas paliktas bloko patikrai, kad kasimo buferį būtų galima patikrinti atskiru keliu. V0.2 atskaita jau buvo parengta su DI pagalba.
