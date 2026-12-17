# Renginio bilietai

4 praktinis darbas · v0.2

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

Antrame terminale įdiek sutartį.

```powershell
cd EventTickets
npm.cmd run deploy
```

Pagal nutylėjimą bilietas kainuoja 1 ETH, o renginyje yra 10 vietų. Kainą (`--price`, ETH) ir vietų skaičių (`--seats`) gali pakeisti diegdamas naują renginį.

```powershell
npm.cmd run deploy -- --price 0.02 --seats 30
```

Trečiame terminale paleisk svetainę ir atidaryk [127.0.0.1:3000](http://127.0.0.1:3000).

```powershell
cd EventTickets/web
npm.cmd ci
npm.cmd run dev
```

„MetaMask“ pridėk `Hardhat Local` tinklą. RPC adresas `http://127.0.0.1:8545`, grandinės ID `31337`, valiuta `ETH`. Iš vietinio „Hardhat“ terminalo į „MetaMask“ importuok tris demonstracines paskyras. `#0` yra organizatorius, `#1` kontrolierius, `#2` dalyvis. Šios paskyros skirtos vietiniam tinklui. `#0` ir `#1` valdo renginį, o bilietą gali pirkti kitos finansuotos paskyros. Viena piniginė gali nusipirkti vieną bilietą.

Diegimas sukuria naują „MIDI uždarymo vakaro“ sutartį ir įrašo jos adresą bei ABI į `EventTickets/web/public/deployment.json`. Atnaujinus puslapį, svetainė iš naujos sutarties nuskaito kainą, vietų skaičių ir įvykių istoriją. Ankstesnio renginio bilietai ir lėšos lieka ankstesnėje sutartyje.

Naudotos versijos yra Node.js 24, Hardhat 3.25.0, Solidity 0.8.28, Next.js 16.5.2, Tailwind CSS 4.3.5 ir ethers 6.17.0.

## Demonstracija ir testai

1. Dalyvio paskyra nusipirk bilietą (`buyTicket`). Organizatoriaus paskyra atidaryk įleidimą (`openAdmission`).
2. Kontrolieriaus paskyra pasirink aktyvų bilietą arba įvesk dalyvio adresą ir patvirtink įėjimą (`validateTicket`). Pakartok patikrą tuo pačiu adresu ir parodyk atmetimą.
3. Organizatorius užbaigia renginį (`finishEvent`) ir atsiima įplaukas (`withdrawProceeds`).
4. Įdiek naują sutartį. Dalyviui nusipirkus bilietą, organizatorius atšaukia renginį (`cancelEvent`), o dalyvis atsiima mokėjimą (`claimRefund`).

Iš `EventTickets` paleisk `npm.cmd test`. Testai tikrina sėkmingą eigą, teises, kainą ir vietų limitą bei pinigų grąžinimą.

Naršyklės bandyme su bandomuoju EIP-1193 teikėju patikrintas tinklo ir paskyros keitimas, transakcijos atmetimas, pirkimas, įėjimas, įplaukų išmokėjimas ir grąžinimas. „Next.js“ build praėjo.


## Šaltiniai ir DI

Remtasi VU 4 praktinės užduoties aprašu, [Solidity](https://docs.soliditylang.org/), [Hardhat](https://hardhat.org/docs/), [Next.js](https://nextjs.org/docs/app) ir [MetaMask dokumentacija](https://docs.metamask.io/wallet/reference/provider-api/). „OpenAI Codex“ padėjo parengti modelį, sutartį, DApp, testus ir README.
