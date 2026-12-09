## 2 darbas – blokų grandinės simuliacija v0.1

`BlockchainSimulation` naudoja .NET 9. Iš repozitorijos šaknies:

```powershell
dotnet build Blockchain.slnx -c Release
cd BlockchainSimulation
dotnet run
dotnet run -- --simulate
```

`dotnet run` atidaro rankinį meniu. Pasirinkus **3**, DEBUG rodo tikslią mokėjimo maišos įvestį ir ID. Automatinio režimo parametrus nustato `appsettings.json` sekcija `Simulation`. Numatytasis seed yra **42**. Generuojama 1 000 sąskaitų ir 10 000 mokėjimų, bloko talpa – 100 mokėjimų, sudėtingumas – 3, o `MaxMiningAttempts` riboja vieno bloko nonce paiešką. Jei paieška išnaudoja limitą, simuliacija sustoja.

Mokėjimų ID, `tx_root` ir bloko antraštės maiša skaičiuojami ta pačia **1 darbo v0.2** funkcija `InputDistributorService.Compute`. `tx_root` yra eilės tvarka sujungtų mokėjimų ID maiša. Seed nustato generatorių ir mokėjimų atrankos atsitiktinumą. Bloko antraštėje naudojamas esamas Unix laikas, todėl bloko maiša, nonce ir kasimo laikas gali kisti tarp paleidimų.

Automatinis režimas darbiniame kataloge perrašo `results/simulation/` failus `initial-accounts.json`, `generated-payments.json` ir `remaining-payments.json`. Paskutiniame faile saugomi fonde likę mokėjimai ir jų priežastys. Jei siuntėjui trūksta lėšų, mokėjimas lieka fonde ir gali būti įtrauktas papildžius balansą.

### Tikras paleidimas su numatytaisiais parametrais

2026-12-09, Release, .NET 9.0.20. Pirmas iškastas blokas:

```text
Priimtas blokas #1
Patvirtinti mokejimai: 100
prev_hash: D4BF5E861FF8459688B5A219612B7D4DB5C3E64759C548E508C6CAE78A454EE3
tx_root: CA6DA8147286AF282CFFA0BE6F50986A4D98177E042AEF0804A3AC5D25FC4402
hash: 000AB54735CC637A22DB0264DFE4143D7711F3852FED2472B65C141813F3CCFA
difficulty: 3
nonce: 1507
Kasimo bandymai: 1508
Kasimo laikas: 8.162 ms
```

```text
Sugeneruoti mokejimai: 10000
Itraukti mokejimai: 9967
Atmesti mokejimai: 0
Like mokejimai: 33
Iskasti blokai: 100
Pradine lesu suma: 490215732
Galutine lesu suma: 490215732
Bendra trukme: 0.943 s
Sustojimo priezastis: Nera ivykdomu mokejimu.
```

Visų galutinių sąskaitų balansai buvo neneigiami. Suskaičiuoti 9 967 įtraukti ir 33 likę mokėjimai. Visų likusių mokėjimų siuntėjams trūko lėšų.
