# Renginio bilietai

Blokų grandinių technologijų 4 darbas, v0.1. Sutartis skirta vienam renginiui. Ji riboja vietų skaičių, leidžia bilietą panaudoti vieną kartą ir saugo dalyvių mokėjimus iki renginio pabaigos arba lėšų grąžinimo.

## Dalyviai ir taisyklės

| Dalyvis | Veiksmai |
| --- | --- |
| Organizatorius | Diegdamas nustato renginio pavadinimą, kainą, vietų skaičių ir kontrolierių. Gali atidaryti įėjimą, užbaigti renginį arba atšaukti, kol vyksta prekyba. Renginiui pasibaigus gali atsiimti įplaukas. |
| Dalyvis | Prekybos metu perka vieną bilietą už tikslią kainą, jei liko vietų. Atšaukus renginį vieną kartą atsiima savo mokėjimą. |
| Kontrolierius | Įėjimo metu pažymi konkretų bilietą panaudotu pagal dalyvio piniginės adresą. |

Renginio būsenos yra `Sales` → `Admission` → `Finished` arba `Sales` → `Cancelled`. Bilietas iš `Active` gali pereiti į `Used` per įėjimą arba į `Refunded` po atšaukimo. Sutartis tikrina būseną, kvietėjo adresą ir mokėjimą sveikaisiais wei. Esminiai pokyčiai registruojami įvykiais. Bilietai susieti su pirkėjo adresu ir neperleidžiami. Viena piniginė atitinka vieną bilietą, tačiau tas pats žmogus gali valdyti daugiau piniginių.

Modelyje svarbios riboto kiekio rezervacijos ir vienkartinis įėjimas. Kontrolieriumi pasitikima tiek, kiek reikia fiziniam įėjimui patvirtinti. Jeigu organizatorius palieka renginį prekybos arba įėjimo būsenoje, mokėjimai lieka sutartyje, kol jis atlieka kitą veiksmą. Šioje versijoje nėra automatinių terminų, o po įėjimo atidarymo renginio atšaukti negalima. Atšaukus renginį, kiekvienas dalyvis pats pateikia grąžinimo transakciją.

## Sekų diagrama

```mermaid
sequenceDiagram
    actor O as Organizatorius
    actor D as Dalyvis
    actor K as Kontrolierius
    participant S as EventTickets
    O->>S: Diegia sutartį ir nustato kainą, talpą, kontrolierių
    D->>S: buyTicket() su tikslia ETH suma
    S-->>D: Aktyvus bilietas
    alt Renginys vyksta
        O->>S: openAdmission()
        K->>S: validateTicket(dalyvio adresas)
        S-->>K: Bilietas panaudotas
        O->>S: finishEvent()
        O->>S: withdrawProceeds()
        S-->>O: Bilietų pardavimo įplaukos
    else Renginys atšaukiamas iki įėjimo
        O->>S: cancelEvent()
        D->>S: claimRefund()
        S-->>D: Grąžinama bilieto kaina
    end
```

Abiem atvejais pinigai laikomi sutartyje iki galutinės renginio būsenos. Dalyvio teisę į grąžinimą arba įėjimą nustato bilieto būsena.

## Paleidimas

Versijos yra Node.js 24, Hardhat 3.25.0, Solidity 0.8.28 ir ethers 6.17.0. Iš repozitorijos šaknies pereik į `EventTickets`, įdiek priklausomybes ir paleisk vietinį mazgą.

```powershell
cd EventTickets
npm.cmd ci
npm.cmd run node
```

Kitame terminale įdiek sutartį į veikiantį mazgą.

```powershell
cd EventTickets
npm.cmd run deploy
```

RPC adresas yra `http://127.0.0.1:8545`, grandinės ID yra `31337`. Diegimo scenarijus sukuria renginį su 10 vietų ir 0,01 ETH bilietu. Jis išveda sutarties adresą ir tris demonstracines Hardhat paskyras. Paskyra `#0` yra organizatorius, `#1` yra kontrolierius, `#2` yra dalyvis. Norint pradėti nuo pradinės būsenos, galima diegti naują sutartį arba perkrauti vietinį mazgą ir pakartoti diegimą. Sutarties ABI yra `artifacts/contracts/EventTickets.sol/EventTickets.json` lauke `abi`.

## Testai

Iš `EventTickets` katalogo paleisk testus.

```powershell
npm.cmd test
```

Keturi testai apima visą sėkmingą eigą, neleistinas paskyras ir veiksmų eilę, neteisingą kainą bei vietų limitą, atšaukimą ir apskaitą. Testai paleidžia atskirą vietinę grandinę atmintyje.

## Šaltiniai ir DI

- Vilniaus universiteto 4 praktinės užduoties aprašas.
- [Hardhat dokumentacija](https://hardhat.org/docs/) ir [Solidity dokumentacija](https://docs.soliditylang.org/).
- Kuriant v0.1, „OpenAI Codex“ padėjo suformuluoti bilietų taisykles ir parengti sutartį, diegimo scenarijų, testus bei README.
