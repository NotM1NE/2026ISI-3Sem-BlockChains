import assert from "node:assert/strict";
import { test } from "node:test";
import { describeWalletError } from "../lib/tickets.ts";

test("shows the nonce Hardhat expects after a local chain reset", () => {
  const error = {
    code: "UNKNOWN_ERROR",
    info: { error: { code: -32603, message: "Nonce too high. Expected nonce to be 0 but got 1." } },
  };

  const message = describeWalletError(error);
  assert.match(message, /nonce 0\b/);
  assert.match(message, /Custom nonce/);
});

test("reads the expected nonce from the original MetaMask error", () => {
  const error = {
    code: -32603,
    data: { originalError: { message: "Nonce too high. Expected nonce to be 2 but got 3." } },
  };

  assert.match(describeWalletError(error), /nonce 2\b/);
});

test("explains a high nonce when the RPC does not give the expected number", () => {
  const message = describeWalletError(new Error("Nonce too high"));

  assert.match(message, /per didelį transakcijos numerį/);
  assert.doesNotMatch(message, /nonce \d/);
});

test("keeps the existing message when the user rejects the transaction", () => {
  assert.equal(describeWalletError({ code: 4001 }), "Veiksmą atmetei MetaMask piniginėje.");
});
