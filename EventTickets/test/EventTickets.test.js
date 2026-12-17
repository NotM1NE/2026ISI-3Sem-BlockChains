import assert from "node:assert/strict";
import { test } from "node:test";
import { network } from "hardhat";

const { ethers } = await network.create();
const [organizer, validator, attendee, stranger] = await ethers.getSigners();
const price = ethers.parseEther("0.01");
const phase = { sales: 0n, admission: 1n, finished: 2n, cancelled: 3n };
const ticket = { none: 0n, active: 1n, used: 2n, refunded: 3n };

async function deploy(capacity = 2) {
  const contract = await ethers.deployContract("EventTickets", [
    "Kino vakaras", price, capacity, validator.address,
  ], organizer);
  await contract.waitForDeployment();
  return contract;
}

test("the attendee uses a ticket once and the organizer collects the price", async () => {
  const contract = await deploy();
  const address = await contract.getAddress();

  await contract.connect(attendee).buyTicket({ value: price });
  assert.equal(await contract.tickets(attendee.address), ticket.active);
  assert.equal(await ethers.provider.getBalance(address), price);

  await contract.openAdmission();
  assert.equal(await contract.phase(), phase.admission);
  await contract.connect(validator).validateTicket(attendee.address);
  assert.equal(await contract.tickets(attendee.address), ticket.used);
  await assert.rejects(contract.connect(validator).validateTicket(attendee.address), /WrongTicket/);

  await contract.finishEvent();
  assert.equal(await contract.phase(), phase.finished);
  const balanceBefore = await ethers.provider.getBalance(organizer.address);
  const receipt = await (await contract.withdrawProceeds()).wait();
  const balanceAfter = await ethers.provider.getBalance(organizer.address);
  assert.equal(balanceAfter + receipt.fee - balanceBefore, price);
  assert.equal(await contract.escrow(), 0n);
  assert.equal(await ethers.provider.getBalance(address), 0n);
  await assert.rejects(contract.withdrawProceeds(), /NoProceeds/);
});

test("another account cannot withdraw the event proceeds", async () => {
  const contract = await deploy();
  const address = await contract.getAddress();

  await contract.connect(attendee).buyTicket({ value: price });
  await contract.openAdmission();
  await contract.finishEvent();

  await assert.rejects(contract.connect(stranger).withdrawProceeds(), /OrganizerOnly/);
  assert.equal(await contract.escrow(), price);
  assert.equal(await ethers.provider.getBalance(address), price);
});

test("only the assigned accounts can manage the event and mark entry", async () => {
  const contract = await deploy();
  await contract.connect(attendee).buyTicket({ value: price });

  await assert.rejects(contract.connect(attendee).openAdmission(), /OrganizerOnly/);
  await assert.rejects(contract.connect(validator).validateTicket(attendee.address), /WrongPhase/);
  assert.equal(await contract.phase(), phase.sales);

  await contract.openAdmission();
  await assert.rejects(contract.connect(stranger).validateTicket(attendee.address), /ValidatorOnly/);
  await assert.rejects(contract.connect(validator).validateTicket(stranger.address), /WrongTicket/);
  await assert.rejects(contract.cancelEvent(), /WrongPhase/);
  assert.equal(await contract.tickets(attendee.address), ticket.active);
  assert.equal(await contract.escrow(), price);
});

test("incorrect payment, repeat purchase and exceeding capacity are rejected", async () => {
  const contract = await deploy(1);
  await assert.rejects(contract.connect(attendee).buyTicket({ value: price - 1n }), /WrongPrice/);
  assert.equal(await contract.ticketsSold(), 0n);
  assert.equal(await contract.escrow(), 0n);

  await contract.connect(attendee).buyTicket({ value: price });
  await assert.rejects(contract.connect(attendee).buyTicket({ value: price }), /WrongTicket/);
  await assert.rejects(contract.connect(stranger).buyTicket({ value: price }), /SoldOut/);
  assert.equal(await contract.ticketsSold(), 1n);
  assert.equal(await contract.escrow(), price);
  assert.equal(await contract.tickets(stranger.address), ticket.none);
});

test("cancellation lets only ticket holders claim their own payment once", async () => {
  const contract = await deploy();
  const address = await contract.getAddress();
  await contract.connect(attendee).buyTicket({ value: price });
  await contract.connect(stranger).buyTicket({ value: price });
  await contract.cancelEvent();
  assert.equal(await contract.phase(), phase.cancelled);
  await assert.rejects(contract.connect(validator).claimRefund(), /WrongTicket/);
  await assert.rejects(contract.withdrawProceeds(), /WrongPhase/);

  const balanceBefore = await ethers.provider.getBalance(attendee.address);
  const receipt = await (await contract.connect(attendee).claimRefund()).wait();
  const balanceAfter = await ethers.provider.getBalance(attendee.address);
  assert.equal(balanceAfter + receipt.fee - balanceBefore, price);
  assert.equal(await contract.tickets(attendee.address), ticket.refunded);
  await assert.rejects(contract.connect(attendee).claimRefund(), /WrongTicket/);
  assert.equal(await contract.escrow(), price);
  assert.equal(await ethers.provider.getBalance(address), price);

  await contract.connect(stranger).claimRefund();
  assert.equal(await contract.escrow(), 0n);
  assert.equal(await ethers.provider.getBalance(address), 0n);
});
