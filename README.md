# 3 darbas – Bitcoin duomenų analizė

## 1. C++ Merkle programa

```powershell
cd BitcoinDataAnalysis
g++ -std=c++20 -I.\work\libbitcoin-system .\merkle\merkle.cpp -o main.exe
.\main.exe .\fixtures\block100000-txids.txt
.\main.exe .\evidence\regtest-txids.txt
```

## 2. RegtestTxidGenerator

```powershell
dotnet run --project .\RegtestTxidGenerator -- .\work\bitcoin-core\bin
```

## 3. Python testas

```powershell
python .\test_merkle.py .\main.exe
```

Testas naudoja išsaugotus C# generatoriaus 111-o `regtest` bloko `txid`.

## 4. BlockchainSimulation (C#)

Iš `BitcoinDataAnalysis` katalogo.

```powershell
# Įprasta simuliacija su savo maiša
dotnet run --project ..\BlockchainSimulation -- --simulate

# Bitcoin Merkle šaknis su dvigubu SHA-256
dotnet run --project ..\BlockchainSimulation -- --bitcoin-merkle .\fixtures\block100000-txids.txt
dotnet run --project ..\BlockchainSimulation -- --bitcoin-merkle .\evidence\regtest-txids.txt
```

## Duomenų failai

- [`fixtures/block100000-txids.txt`](BitcoinDataAnalysis/fixtures/block100000-txids.txt) – keturi Bitcoin mainnet bloko Nr. 100 000 transakcijų ID bloko eilės tvarka. Tai C++ programos įvestis.
- [`evidence/regtest-txids.txt`](BitcoinDataAnalysis/evidence/regtest-txids.txt) – du C# generatoriaus 111-o bloko `txid`. Pirmas yra `coinbase`, antras – 1 BTC mokėjimas. Merkle šaknis yra `34e0595830e8b1dcebe50154ad56c3c0205b390f4f4503657c6c2a10811ce3b1`.

## 5. v0.2 – mokėjimas prieš ir po patvirtinimo

Iš `BitcoinDataAnalysis` katalogo paleisk C# laboratoriją. `work/bitcoin-core/bin` turi būti patikrintas oficialus Bitcoin Core 30.2 Windows leidimas.

```powershell
dotnet run --project .\RegtestTxidGenerator -- .\work\bitcoin-core\bin
```

Programa paleidžia vietinį `regtest` mazgą, sukuria `MIF` ir `student` pinigines, iškasa 110 blokų pagal `appsettings.json` ir išsiunčia 1 bandomąjį BTC. Prieš kasant kitą bloką mokėjimas turi 0 patvirtinimų ir yra `mempool`. Iškasus bloką Nr. 111, jis turi 1 patvirtinimą ir iš `mempool` dingsta.

Paleidimo metu patikrinta, kad pradinis mazgas turėjo 0 blokų ir 0 ryšių. Po 110 blokų `MIF` piniginėje buvo 500 BTC, kuriuos galima išleisti, ir 5 000 BTC dar nesubrendusių atlygių.

- `regtest-json/<bloko-maiša>/lab.json` išsaugo pradinio mazgo RPC atsakymus su stebėjimo laiku, kasėjo balansą, `before` ir `after` būsenas, bloko maišą bei mokėjimo baitus ir dekoduotus laukus.
- `regtest-json/<bloko-maiša>/prevouts.json` išsaugo prieš mokėjimą užfiksuotas neišleistas `MIF` išvestis.
- Meniu įvedus `111`, programa parodo bloko transakcijų ID ir Merkle šaknį bei išsaugo bloko antraštės JSON.

Baigęs įvesk `q`. Programa sustabdys savo laikiną mazgą, o JSON ataskaitos liks `regtest-json` aplanke.
