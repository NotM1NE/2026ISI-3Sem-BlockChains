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
