import { network } from "hardhat";

const { ethers } = await network.create();
const [organizer, validator, attendee] = await ethers.getSigners();

const tickets = await ethers.deployContract("EventTickets", [
  "Studentų kino vakaras",
  ethers.parseEther("0.01"),
  10,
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
