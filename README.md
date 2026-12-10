## 2 darbas – blokų grandinės simuliacija v0.1

`BlockchainSimulation` naudoja .NET 9. Programa atrenka įvykdomus mokėjimus, iškasa bloką ir po galutinės patikros atnaujina grandinę, balansus bei mokėjimų fondą.

### Paleidimas

Komandos vykdomos iš repozitorijos šaknies.

```powershell
dotnet build Blockchain.slnx -c Release
cd BlockchainSimulation
dotnet run -c Release
dotnet run -c Release -- --simulate
```

Pirma paleidimo komanda atidaro rankinį meniu. Pasirinkus **3**, DEBUG rodo tikslią mokėjimo maišos įvestį ir ID. Pasirinkus **5**, programa bando iškasti bloką iš laukiančių mokėjimų. Antra paleidimo komanda visą simuliaciją vykdo automatiškai.

### Kaip veikia simuliacija

`appsettings.json` sekcijos `Simulation` numatytieji parametrai yra `Seed = 42`, 1 000 sąskaitų, 10 000 mokėjimų ir iki 100 mokėjimų viename bloke. Kai `Difficulty = 3`, bloko antraštės maiša turi prasidėti `000`. Programa didina `nonce` ir perskaičiuoja maišą. Išnaudojus `MaxMiningAttempts` vienam blokui, simuliacija sustoja.

Mokėjimų ID, `tx_root` ir bloko antraštės maišai naudojama **1 darbo v0.2** funkcija `InputDistributorService.Compute`. `tx_root` yra pagal jų tvarką bloke sujungtų mokėjimų ID maiša. Ankstesnio bloko maiša susieja blokus, o antraštės Unix laikas reiškia, kad tarp paleidimų gali kisti bloko maiša, `nonce` ir kasimo trukmė.

Atrenkant mokėjimus naudojama balansų kopija. Mokėjimas, kuriam trūksta lėšų, lieka fonde ir gali būti įtrauktas vėliau. Tik iš naujo patikrinusi bloką programa atnaujina patvirtintus balansus ir pašalina įtrauktus mokėjimus iš fondo.

### Simuliacijos JSON failai

Paleidus iš `BlockchainSimulation` katalogo, failai rašomi į `BlockchainSimulation/results/simulation/`. Kiekvienas v0.1 paleidimas perrašo pirmus tris failus.

| Failas | Turinys |
| --- | --- |
| `initial-accounts.json` | Sugeneruotos sąskaitos ir jų balansai prieš pirmą mokėjimą. |
| `generated-payments.json` | Visi sugeneruoti mokėjimai su siuntėju, gavėju, suma, eilės numeriu ir ID. |
| `remaining-payments.json` | Fonde likę mokėjimai ir jų atidėjimo priežastys. |
| `rejected-payments.json` | Papildomas pridėto rinkinio failas su atmestais mokėjimais. Rinkinyje jis tuščias. V0.1 atmetimų skaičių rodo konsolės suvestinėje ir šio failo negeneruoja. |

**Pridėto JSON rinkinio patikra.** Jame yra 1 000 pradinių sąskaitų, 10 000 mokėjimų su unikaliais ID ir 34 fonde likę mokėjimai. Visų 34 priežastis yra lėšų trūkumas. Pradinių balansų suma lygi 490 215 732. Žemiau išsaugota kito paleidimo konsolės suvestinė, kurioje liko 33 mokėjimai.

### Tikras v0.1 paleidimas

2026-12-09 · Release · .NET 9.0.20 · `Seed = 42`

| Rodiklis | Rezultatas |
| --- | ---: |
| Sugeneruotos sąskaitos | 1 000 |
| Sugeneruoti mokėjimai | 10 000 |
| Į blokų grandinę įtraukti mokėjimai | 9 967 |
| Atmesti mokėjimai | 0 |
| Fonde likę mokėjimai | 33 |
| Iškasti blokai | 100 |
| Bendra lėšų suma prieš ir po simuliacijos | 490 215 732 |
| Bendra trukmė | 0,943 s |

Simuliacija sustojo, kai fonde nebeliko tuo metu įvykdomų mokėjimų. Visų 33 likusių mokėjimų siuntėjams trūko lėšų. Galutiniai balansai buvo neneigiami, o mokėjimų apskaita sutapo: `9 967 + 0 + 33 = 10 000`.

#### Pirmas iškastas blokas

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
