import { mkdir, rename, writeFile } from "node:fs/promises";
import { parseArgs } from "node:util";
import { MaxUint256, parseEther } from "ethers";
import { artifacts, network, tasks } from "hardhat";

const { values } = parseArgs({
  args: import.meta.main ? process.argv.slice(2) : [],
  options: {
    price: { type: "string", default: "1" },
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
if (price <= 0n || price > MaxUint256) throw new RangeError(priceError);

const seats = /^\d+$/.test(values.seats) ? BigInt(values.seats) : 0n;
if (seats <= 0n || seats > MaxUint256) {
  throw new RangeError("--seats turi būti teigiamas sveikasis skaičius, pvz. 30.");
}

if (import.meta.main) await tasks.getTask("build").run({ quiet: true });
const connection = await network.create(import.meta.main ? "localhost" : undefined);
const { ethers } = connection;
const [organizer, validator, attendee] = await ethers.getSigners();

const tickets = await ethers.deployContract("EventTickets", [
  "MIDI uždarymo vakaras",
  price,
  seats,
  validator.address,
], organizer);
await tickets.waitForDeployment();

const address = await tickets.getAddress();
const { chainId } = await ethers.provider.getNetwork();

if (connection.networkName === "localhost" && connection.networkConfig.type === "http") {
  const { abi } = await artifacts.readArtifact("EventTickets");
  const rpcUrl = await connection.networkConfig.url.getUrl();
  const directory = new URL("../web/public/", import.meta.url);
  const file = new URL("deployment.json", directory);
  const temporary = new URL("deployment.json.tmp", directory);
  const deployment = { address, chainId: Number(chainId), rpcUrl, abi };

  await mkdir(directory, { recursive: true });
  await writeFile(temporary, JSON.stringify(deployment, null, 2) + "\n");
  await rename(temporary, file);
  console.log("Svetainės nustatymai: web/public/deployment.json");
}

console.log(`Sutartis: ${address}`);
console.log(`Chain ID: ${chainId}`);
console.log(`Organizatorius (#0): ${organizer.address}`);
console.log(`Kontrolierius (#1): ${validator.address}`);
console.log(`Dalyvis (#2): ${attendee.address}`);
console.log(`Bilieto kaina: ${ethers.formatEther(await tickets.ticketPrice())} ETH`);
console.log(`Vietų skaičius: ${await tickets.capacity()}`);
