# 3 darbas – Bitcoin duomenų analizė

Komandos vykdomos iš `BitcoinDataAnalysis` katalogo, jei prie komandos nenurodyta repozitorijos šaknis. Ankstesnių darbų istorija saugoma atskirose šakose.

## 1 užduoties dalis. Merkle medis su Libbitcoin

[C++ programa](BitcoinDataAnalysis/merkle/merkle.cpp) naudoja tikslų [Libbitcoin-system commit `f69c36949283811e53df4ae84aef4502b316d3d8`](https://github.com/libbitcoin/libbitcoin-system/tree/f69c36949283811e53df4ae84aef4502b316d3d8) ir jo C++20 API `bitcoin_hash(left, right)`. API iš dviejų 32 baitų reikšmių skaičiuoja dvigubą SHA-256. Aukštesniems lygiams išlaikoma vidinė baitų tvarka. Rodomi HEX txid dekoduojami ir apverčiami į vidinę tvarką, o galutinė šaknis apverčiama į RPC rodymo tvarką. Inputas perduodamas bloko tvarka, įskaitant coinbase. Neporinis mazgas dubliuojamas, vienas lapas jau yra šaknis, tuščias ar netaisyklingas failas atmetamas.

Kompiliuota su „MSYS2 UCRT64“ **GCC 15.2.0**. Libbitcoin `version.hpp` sugeneruotas su **CMake 4.3.1** ir „Visual Studio 2026“ MSVC 19.51. Įrankiai turi būti komandų kelyje. Programai pakanka Libbitcoin antraštėse įgyvendinto porų maišos API.

```powershell
$libbitcoin = Join-Path $PWD 'work/libbitcoin-system'
$build = Join-Path $PWD 'work/libbitcoin-build'
$exe = Join-Path $PWD 'work/merkle.exe'
New-Item work -ItemType Directory -Force | Out-Null
git clone https://github.com/libbitcoin/libbitcoin-system.git $libbitcoin
git -C $libbitcoin checkout f69c36949283811e53df4ae84aef4502b316d3d8
cmake -S "$libbitcoin/builds/cmake" -B $build -G 'Visual Studio 18 2026' -A x64 -Dwith-tests=OFF -DBUILD_SHARED_LIBS=OFF
g++ -std=c++20 -O2 -Wall -Wextra "-I$libbitcoin/include" "-I$build/include" .\merkle\merkle.cpp -o $exe
& $exe .\fixtures\block100000-txids.txt
& $exe .\evidence\regtest-txids.txt
py -3.14 test_merkle.py $exe
```

Abu įėjimus galima patikrinti ir atskiru antro darbo demonstraciniu režimu. Iš repozitorijos šaknies:

```powershell
dotnet run --project BlockchainSimulation -c Release -- --bitcoin-merkle BitcoinDataAnalysis/fixtures/block100000-txids.txt
dotnet run --project BlockchainSimulation -c Release -- --bitcoin-merkle BitcoinDataAnalysis/evidence/regtest-txids.txt
```

| Vektorius | Libbitcoin, C# ir šaltinio antraštė |
| --- | --- |
| Mainnet blokas 100 000 | `f3e94742aca4b5ef85488dc37c06c3282295ffec960994b2c0d5ac2a25a95766` |
| Vietinis regtest blokas 102 | `22ece7f2fb479935063c7ab736be016e88e029743f278b69a31a6fcf2b2c73c4` |

Mainnet 100 000 txid gauti iš užduoties vektoriaus. Per [viešą Bitcoin RPC](https://bitcoin.publicnode.com/) iškviesti getblockhash ir abu getblockheader variantai. Išsaugotas [RPC atsakymas](BitcoinDataAnalysis/fixtures/block100000-rpc.json) sutapo su [Blockstream Esplora antrašte](https://blockstream.info/block/000000000003ba27aa200b1cecaad478d2b00432346c3f1f3986da1afd33e506) ir abiem Merkle programomis. Regtest šaknis tikrinta per vietinį Bitcoin Core RPC.

**Patikra.** Praėjo 11 Merkle atvejų, įskaitant istorinį ir išsaugotą vietinį regtest vektorių. Skaičiavimą ir patikrą padėjo parengti „OpenAI Codex“.

## 2 užduoties dalis. Vietinis Bitcoin Core ir vienas mokėjimas

Patikrinta 2026-12-10 „Windows x64“ aplinkoje, naudojant `bitcoind` ir `bitcoin-cli` **30.2.0**, „Python“ **3.14.3**, „GnuPG“ iš „Git for Windows“ ir „PowerShell“. [Oficialaus Windows archyvo](https://bitcoincore.org/bin/bitcoin-core-30.2/) SHA-256 suma sutapo su pasirašytu `SHA256SUMS`. Su [Bitcoin Core Guix statytojų raktais](https://github.com/bitcoin-core/guix.sigs/tree/15aa366609653998c5254acc697cf04c373ed8c5/builder-keys) patikrinti aštuoni galiojantys parašai. Archyvas ir parašų duomenys nurodyti [core-verification.json](BitcoinDataAnalysis/evidence/core-verification.json); atsisiuntimo patikros eiga naudojama iš [Bitcoin Core dokumentacijos](https://bitcoincore.org/en/download/).

Komandos iš `BitcoinDataAnalysis` katalogo. `$bin` pakeisk į patikrinto ir išskleisto Bitcoin Core archyvo `bin` katalogą. `node-data` turi būti naujas, jei nori atkurti visą laboratoriją nuo nulio. Programos naudoja tik standartinę Python biblioteką, o RPC kviečia per oficialų `bitcoin-cli`. Taip mazgas ir Python naudoja tą patį tinklą, katalogą bei vietinį autentifikavimą.

```powershell
$bin = 'C:\kelias\iki\bitcoin-30.2\bin'
py -3.14 -m venv --without-pip .venv
$python = '.\.venv\Scripts\python.exe'
& $python regtest_lab.py --bitcoind "$bin\bitcoind.exe" --bitcoin-cli "$bin\bitcoin-cli.exe" --datadir .\node-data --evidence .\local-evidence
```

Scenarijus paleidžia `regtest` mazgą, kurio RPC pasiekiamas tik iš šio kompiuterio, ir išsaugo `getblockchaininfo`, `getnetworkinfo` bei `getconnectioncount`. Sukuriamos dvi piniginės, sugeneruojamas pirmas 101 blokas ir iš mokėtojo nusiunčiamas 1 regtest BTC. Gavėjo būsena įrašoma prieš ir po naujo bloko. Esamai laboratorijai analizuoti naudok jos duomenų katalogą bei išsaugotus rezultatus.

| Stebėjimas | Atlikto bandymo rezultatas |
| --- | --- |
| Naujas mazgas | `regtest`, 0 blokų, 0 ryšių |
| MIF po 101 bloko | 50 BTC galima išleisti, 5 000 BTC dar nesubrendę |
| Mokėjimas prieš bloką | 0 patvirtinimų, mempool yra 1 mokėjimas |
| Mokėjimas po bloko | 1 patvirtinimas, mempool tuščias |
| Blokas | Aukštis 102, coinbase ir mūsų mokėjimas |

Mokėjimas `5fc0535f4e6de1ff88f917ba28a3d4a3e5dc98915952fe27cc7fbd4aba45785d` pateko į bloką `34fb8f5ad53e686d5506e1770700b41708c427860b1291d8f0d8cfd969bef104`. [Laboratorijos įrodymai](BitcoinDataAnalysis/evidence/lab.json) gauti 2026-12-10 12:37 Vilniaus laiku (JSON laikas pateiktas UTC). Vietinė mazgo būsena ir darbo piniginės lieka `node-data/`.

### Greita demonstracija šioje darbo kopijoje

Šiame kompiuteryje patikrinti vykdomieji failai jau yra ignoruojamame `work/bitcoin-core/bin/`, o sustabdyta 102 blokų laboratorijos būsena – `node-data/`. Atnaujinti tą pačią būseną galima viename terminale paleidus:

```powershell
$bin = (Resolve-Path .\work\bitcoin-core\bin).Path
& "$bin\bitcoind.exe" -regtest -datadir="$((Resolve-Path .\node-data).Path)" -server=1 -listen=0 -connect=0 -dnsseed=0 -rpcbind=127.0.0.1
```

Atkurto mazgo būseną gali patikrinti per `bitcoin-cli -regtest -datadir=./node-data getblockchaininfo`. Baigęs stabdyk šį mazgą komanda `bitcoin-cli -regtest -datadir=./node-data stop`. Naujam mokėjimui rinkis kitą duomenų katalogą.
