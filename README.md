# Renginio bilietai

4 praktinis darbas · v0.1

Sutartis valdo vieno renginio bilietus. Viena piniginė gali nusipirkti vieną bilietą, kol yra laisvų vietų. Bilietą galima panaudoti vieną kartą.

## Dalyviai

- **Organizatorius** nustato kainą ir vietų skaičių, atidaro įleidimą ir pasibaigus renginiui atsiima įplaukas. Iki įleidimo gali atšaukti renginį.
- **Dalyvis** sumoka už bilietą. Jei renginys atšaukiamas, pats atsiima sumokėtą sumą.
- **Kontrolierius** prie įėjimo pažymi bilietą panaudotu pagal dalyvio piniginės adresą.

Sutartis tikrina paskyrą, veiksmų eilę ir mokėjimo sumą. Fizinį įėjimą patvirtina kontrolierius. Jei organizatorius renginio neužbaigia arba neatšaukia, pinigai lieka sutartyje.

## Sekų diagrama

```mermaid
sequenceDiagram
    actor O as Organizatorius
    actor D as Dalyvis
    actor K as Kontrolierius
    participant S as Sutartis
    O->>S: Įdiegia sutartį ir nustato kainą bei vietų skaičių
    D->>S: buyTicket() su bilieto kaina
    alt Renginys vyksta
        O->>S: openAdmission()
        K->>S: validateTicket(dalyvio adresas)
        O->>S: finishEvent()
        O->>S: withdrawProceeds()
    else Renginys atšaukiamas iki įleidimo
        O->>S: cancelEvent()
        D->>S: claimRefund()
    end
```

## Paleidimas

Su Node.js 24 iš projekto šaknies paleisk vietinį tinklą.

```powershell
cd EventTickets
npm.cmd ci
npm.cmd run node
```

Kitame terminale įdiek sutartį ir paleisk testus.

```powershell
cd EventTickets
npm.cmd run deploy
npm.cmd test
```

Vietinis tinklas veikia adresu `http://127.0.0.1:8545`, grandinės ID yra `31337`. Paleidus diegimą be parametrų, sukuriamas 10 vietų renginys su 0,01 ETH bilietu. Paskyra `#0` yra organizatorius, `#1` kontrolierius, `#2` dalyvis.

Norėdamas pasirinkti bilieto kainą ETH ir vietų skaičių, diegdamas perduok `--price` ir `--seats`.

```powershell
npm.cmd run deploy -- --price 0.02 --seats 30
```

Keturi testai tikrina sėkmingą eigą, teises, kainą ir vietų limitą bei pinigų grąžinimą. Norėdamas pradėti demonstraciją iš naujo, pakartok diegimą.

## Šaltiniai ir DI

Remtasi VU 4 praktinės užduoties aprašu, [Solidity dokumentacija](https://docs.soliditylang.org/) ir [Hardhat dokumentacija](https://hardhat.org/docs/). „OpenAI Codex“ padėjo parengti modelį, kodą, testus ir README.
