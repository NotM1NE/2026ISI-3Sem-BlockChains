# Renginio bilietai

4 praktinis darbas · v0.3

Sutartis valdo vieno renginio bilietus. Viena piniginė gali nusipirkti vieną bilietą, kol yra laisvų vietų. Bilietą galima panaudoti vieną kartą.

## Dalyviai

- **Organizatorius** nustato kainą ir vietų skaičių, atidaro įleidimą ir pasibaigus renginiui atsiima įplaukas. Iki įleidimo gali atšaukti renginį.
- **Dalyvis** sumoka už bilietą. Jei renginys atšaukiamas, pats atsiima sumokėtą sumą.
- **Kontrolierius** prie įėjimo pažymi bilietą panaudotu pagal dalyvio piniginės adresą.

Sutartis tikrina paskyrą, veiksmų eilę ir mokėjimo sumą. Fizinį įėjimą patvirtina kontrolierius. Jei organizatorius renginio neužbaigia arba neatšaukia, pinigai lieka sutartyje.

## Sekų diagrama

![Renginio bilietų pirkimas, įėjimo patikra, įplaukų išmokėjimas ir pinigų grąžinimas](EventTickets/docs/Renginio-bilietai.png)

[Redaguojama „draw.io“ diagrama](EventTickets/docs/Renginio-bilietai.drawio)

## Gas sąnaudų analizė

Iš EventTickets katalogo paleisk analizę. Ji naudoja laikiną vietinę Hardhat grandinę, išmatuoja tris transakcijas ir parodo gasUsed, gasPrice bei sumokėtą mokestį. Kainos ir vietų skaičius nurodyti scenarijuje.

Paleisk `npm.cmd run gas` iš EventTickets katalogo.

Viena eth_call užklausa tik perskaito bilieto kainą. Ji nekeičia sutarties būsenos ir nėra transakcija. Mokesčio pavyzdys priklauso nuo tuo metu naudotos tinklo gas kainos.

Paskutinio vietinio paleidimo pavyzdys:

| Veiksmas | Sutarties funkcija | Keičiami duomenys | gasUsed | Gas kaina (gwei) | Mokestis (ETH) |
| --- | --- | --- | ---: | ---: | ---: |
| Bilieto pirkimas | buyTicket() | Bilietas, parduotų bilietų skaičius, escrow | 92490 | 0.975362911 | 0.00009021131563839 |
| Įėjimo atidarymas | openAdmission() | Renginio būsena | 45080 | 0.853818428 | 0.00003849013473424 |
| Bilieto patikra | validateTicket(attendee) | Dalyvio bilieto būsena | 30865 | 0.7472515 | 0.0000230639175475 |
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

Iš `EventTickets` paleisk `npm.cmd test` sutarties testams. Iš `EventTickets/web` tą pačią komandą paleisk piniginės klaidų testams.

Naršyklės bandyme su bandomuoju EIP-1193 teikėju patikrintas tinklo ir paskyros keitimas, transakcijos atmetimas, pirkimas, įėjimas, įplaukų išmokėjimas ir grąžinimas. „Next.js“ build praėjo.

- [Nupirktas bilietas kompiuterio ekrane](EventTickets/docs/bilietas.png)
- [Grąžintas mokėjimas telefono ekrane](EventTickets/docs/grazinimas.png)

## v0.3 DI peržiūra

Prieš peržiūrą v0.2 užfiksuota žyma `task-4-v0.2`. Peržiūrai naudotas „OpenAI Codex“ (GPT-6).

- **Piniginės klaida.** „Ką rodyti, kai Hardhat grąžina `Nonce too high`?“ v0.2 rodė bendrą klaidą. v0.3 iš RPC pranešimo paima skaičių, kurio laukia vietinis tinklas, ir nurodo jį įrašyti į „MetaMask“ lauką „Custom nonce“. Kai RPC skaičiaus nepateikia, rodoma tik klaidos priežastis.
- **Išmokėjimo teisės.** „Ar svetima paskyra gali atsiimti įplaukas ir ar atmestas kvietimas keičia apskaitą?“ Sutartis jau atmeta tokį kvietimą su `OrganizerOnly`. Pridėtas testas tikrina, kad po atmetimo liktų ta pati apskaitoma suma ir tas pats sutarties ETH balansas.

Abi versijos tikrintos su Node.js 24.19.0. Į v0.2 žymos kopiją įdėti du v0.3 testų failai (`EventTickets/test/EventTickets.test.js` ir `EventTickets/web/checks/wallet-errors.mjs`). Abiejose versijose sutarties testai paleisti su `npm.cmd test` naujame „Hardhat“ tinkle atmintyje. Piniginės klaidų testai paleisti iš `EventTickets/web` su `node --test checks/wallet-errors.mjs`, naudojant tuos pačius RPC klaidų pavyzdžius.

| Patikra | v0.2 | v0.3 |
| --- | --- | --- |
| Sutarties testai | 5 iš 5 | 5 iš 5 |
| Piniginės klaidų testai | 1 iš 4. Trys `nonce` atvejai grąžino bendrą tekstą. | 4 iš 4 |

Naršyklės bandyme Hardhat atmetė transakciją su `nonce 1`, kai laukė `nonce 0`. Puslapis parodė `nonce 0`, parduotų bilietų skaičius liko 0, o pakartotas pirkimas pavyko. Galutinė versija pažymėta `task-4-v0.3`.

## Šaltiniai ir DI

Remtasi VU 4 praktinės užduoties aprašu, [Solidity](https://docs.soliditylang.org/), [Hardhat](https://hardhat.org/docs/), [Next.js](https://nextjs.org/docs/app) ir [MetaMask dokumentacija](https://docs.metamask.io/wallet/reference/provider-api/). „OpenAI Codex“ padėjo parengti modelį, sutartį, DApp, testus ir README.
