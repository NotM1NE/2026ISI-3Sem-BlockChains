# 3 darbas – Bitcoin duomenų analizė

## 1. C++ Merkle programa

```powershell
cd BitcoinDataAnalysis
g++ -std=c++20 -O2 -static -I.\work\libbitcoin-system\include -I.\work\libbitcoin-build\include .\merkle\merkle.cpp -o .\main.exe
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

Iš `BitcoinDataAnalysis` katalogo. `work/bitcoin-core/bin` turi būti patikrintas oficialus Bitcoin Core 30.2 Windows leidimas.

```powershell
$bin = (Resolve-Path .\work\bitcoin-core\bin).Path
$run = Get-Date -Format yyyyMMdd-HHmmss
$data = ".\work\node-data-$run"
$results = ".\work\local-evidence-$run"
python .\regtest_lab.py --bitcoind "$bin\bitcoind.exe" --bitcoin-cli "$bin\bitcoin-cli.exe" --datadir $data --evidence $results
```

Scenarijus naujame `regtest` mazge sukuria `MIF` ir `student` pinigines, iškasa 101 bloką ir išsiunčia 1 BTC. Išvestyje `before` turi rodyti 0 patvirtinimų ir `in_mempool: true`, o `after` – 1 patvirtinimą ir `in_mempool: false`. Mokėjimas patenka į bloką Nr. 102.

- `$results\lab.json` – pradinė mazgo būsena, balansai po 101 bloko, mokėjimo būsena prieš ir po kasimo, bloko hash ir neapdorota transakcija.
- `$results\prevouts.json` – prieš mokėjimą užfiksuotos neišleistos `MIF` išvestys. Jų vertės reikalingos `v0.3` mokesčiui apskaičiuoti.

Šios laboratorijos išvestys sukuriamos paleidus komandą. Merkle testas atskirai naudoja anksčiau išsaugotus 111-o bloko `txid`.

Baigęs sustabdyk šį mazgą. Jei iškart tęsi `v0.3` analizę, naudok tuos pačius `$data` ir `$results` katalogus.

```powershell
& "$bin\bitcoin-cli.exe" -regtest "-datadir=$((Resolve-Path $data).Path)" stop
```
