import { mkdir, rename, writeFile } from "node:fs/promises";
import { artifacts, network } from "hardhat";

const connection = await network.create();
const { ethers } = connection;
const [organizer, validator, attendee] = await ethers.getSigners();

const tickets = await ethers.deployContract("EventTickets", [
  "MIDI uždarymo vakaras",
  ethers.parseEther("1"),
  10,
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
