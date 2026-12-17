import { parseArgs } from "node:util";
import { MaxUint256, parseEther } from "ethers";
import { network, tasks } from "hardhat";

const { values } = parseArgs({
  args: import.meta.main ? process.argv.slice(2) : [],
  options: {
    price: { type: "string", default: "0.01" },
    seats: { type: "string", default: "10" },
  },
});

const priceError = "--price turi būti teigiama ETH suma, pvz. 0.02.";
let price;

try {
  price = parseEther(values.price);
} catch {
  throw new RangeError(priceError);
}

if (price <= 0n || price > MaxUint256)
  throw new RangeError(priceError);

const seats = /^\d+$/.test(values.seats) ? BigInt(values.seats) : 0n;
if (seats <= 0n || seats > MaxUint256) {
  throw new RangeError("--seats turi būti teigiamas sveikasis skaičius, pvz. 30.");
}

if (import.meta.main)
  await tasks.getTask("build").run({ quiet: true });
//Prisijungia prie vietinio tinklo
const { ethers } = await network.create(import.meta.main ? "localhost" : undefined);

// Pasiima tinklo paruoštas paskyras organizatoriui, kontrolieriui ir dalyviui
const [organizer, validator, attendee] = await ethers.getSigners();

const tickets = await ethers.deployContract("EventTickets", [
  "Studentų uždarymo vakaras",
  price,
  seats,
  validator.address,
], organizer);
await tickets.waitForDeployment();

console.log(`Sutartis: ${await tickets.getAddress()}`);
console.log(`Chain ID: ${(await ethers.provider.getNetwork()).chainId}`);
console.log(`Organizatorius (#0): ${organizer.address}`);
console.log(`Kontrolierius (#1): ${validator.address}`);
console.log(`Dalyvis (#2): ${attendee.address}`);
console.log(`Bilieto kaina: ${ethers.formatEther(await tickets.ticketPrice())} ETH`);
console.log(`Vietų skaičius: ${await tickets.capacity()}`);
