# 3 darbas – Bitcoin duomenų analizė

## 1. C++ Merkle programa

```powershell
cd BitcoinDataAnalysis
g++ -std=c++20 -O2 -static -I.\work\libbitcoin-system .\merkle\merkle.cpp -o .\main.exe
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

Pakeitus `regtest-txids.txt`, `REGTEST_ROOT` teste turi atitikti to paties bloko Merkle šaknį iš Bitcoin Core.

## 4. BlockchainSimulation (C#)

Iš `BitcoinDataAnalysis` katalogo.

```powershell
# Įprasta simuliacija su savo maiša
dotnet run --project ..\BlockchainSimulation -- --simulate

# Bitcoin Merkle šaknis su dvigubu SHA-256
dotnet run --project ..\BlockchainSimulation -- --bitcoin-merkle ..\BitcoinDataAnalysis\fixtures\block100000-txids.txt
dotnet run --project ..\BlockchainSimulation -- --bitcoin-merkle ..\BitcoinDataAnalysis\evidence\regtest-txids.txt
```

## Duomenų failai

- [`fixtures/block100000-txids.txt`](BitcoinDataAnalysis/fixtures/block100000-txids.txt) – keturi Bitcoin mainnet bloko Nr. 100 000 transakcijų ID bloko eilės tvarka. Tai C++ programos įvestis.
- [`fixtures/block100000-rpc.json`](BitcoinDataAnalysis/fixtures/block100000-rpc.json) – išsaugoti to paties bloko RPC duomenys: bloko hash, antraštės laukai, Merkle šaknis (`merkleroot`) ir visa 80 baitų antraštė hex formatu (`raw_header`). Su `merkleroot` palyginam C++ rezultatą.
- [`evidence/regtest-txids.txt`](BitcoinDataAnalysis/evidence/regtest-txids.txt) – du pasirinkto vietinio bloko transakcijų ID: pirmoje eilutėje `coinbase` (kasimo atlygis), antroje – bandomasis 1 BTC mokėjimas. Abu ID iš to paties bloko įrašomi ranka.
