import { formatEther, formatUnits } from "ethers";
import { network, tasks } from "hardhat";

await tasks.getTask("build").run({ quiet: true });

const { ethers } = await network.create();
const [organizer, validator, attendee] = await ethers.getSigners();
const price = ethers.parseEther("0.01");

const tickets = await ethers.deployContract("EventTickets", [
  "MIDI uždarymo vakaras",
  price,
  10n,
  validator.address,
], organizer);
await tickets.waitForDeployment();

const measurements = [];

async function record(action, functionName, changedData, transaction) {
  const submitted = await transaction;
  const receipt = await submitted.wait();
  const gasPrice = receipt.gasPrice;
  const fee = receipt.gasUsed * gasPrice;

  measurements.push({
    action,
    functionName,
    changedData,
    gasUsed: receipt.gasUsed,
    gasPrice,
    fee,
  });
}

await record(
  "Bilieto pirkimas",
  "buyTicket()",
  "bilietas, parduotų bilietų skaičius, escrow",
  tickets.connect(attendee).buyTicket({ value: price }),
);

await record(
  "Įėjimo atidarymas",
  "openAdmission()",
  "renginio būsena",
  tickets.connect(organizer).openAdmission(),
);

await record(
  "Bilieto patikra",
  "validateTicket(attendee)",
  "dalyvio bilieto būsena",
  tickets.connect(validator).validateTicket(attendee.address),
);

const latestBlock = await ethers.provider.getBlock("latest");

console.log("Gas sąnaudų matavimai vietiniame Hardhat tinkle");
console.log("Tik skaitymo eth_call ticketPrice(): " + formatEther(await tickets.ticketPrice()) + " ETH");
console.log("Bloko gas limitas: " + latestBlock.gasLimit);
console.log("");
console.log("| Veiksmas | Sutarties funkcija | Keičiami duomenys | gasUsed | Gas kaina (gwei) | Mokestis (ETH) |");
console.log("| --- | --- | --- | ---: | ---: | ---: |");

for (const item of measurements) {
  console.log(
    "| " + item.action + " | " + item.functionName + " | " + item.changedData + " | " +
    item.gasUsed + " | " + formatUnits(item.gasPrice, "gwei") + " | " + formatEther(item.fee) + " |",
  );
}