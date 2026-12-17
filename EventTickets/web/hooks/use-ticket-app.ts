import { BrowserProvider, Contract } from "ethers";
import { useEffect, useRef, useState } from "react";
import { describeWalletError, loadDeployment, readEvent } from "../lib/tickets";
import type { Action, Deployment, EventSnapshot, Notice } from "../lib/tickets";
import { useWallet } from "./use-wallet";

type View = { deployment: Deployment; event: EventSnapshot; revision: number };

function roleName(event: EventSnapshot | null, account: string | null) {
  if (!event || !account) return null;
  if (account === event.organizer) return "Organizatorius";
  if (account === event.validator) return "Kontrolierius";
  return "Dalyvis";
}

export function useTicketApp() {
  const [view, setView] = useState<View | null>(null);
  const [readError, setReadError] = useState("");
  const [revision, setRevision] = useState(0);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [pending, setPending] = useState(false);
  const transactionLock = useRef(false);
  const wallet = useWallet(setNotice);
  const { account } = wallet;

  useEffect(() => {
    let active = true;
    async function load() {
      try {
        const deployment = await loadDeployment();
        const event = await readEvent(deployment, account);
        if (active) {
          setView({ deployment, event, revision });
          setReadError("");
        }
      } catch (error) {
        if (active) {
          setView(null);
          setReadError(error instanceof Error ? error.message : "Nepavyko nuskaityti renginio.");
        }
      }
    }
    void load();
    return () => { active = false; };
  }, [account, revision]);

  const event = view?.event ?? null;
  const deployment = view?.deployment ?? null;
  const rightNetwork = deployment !== null && wallet.chain === deployment.chainId;
  const actionsEvent = account && rightNetwork && event?.account === account ? event : null;
  const refreshing = view !== null && view.revision !== revision;

  function refresh() { setRevision((value) => value + 1); }

  async function transact(action: Action, attendee?: string) {
    if (!wallet.wallet || !account || !deployment || !actionsEvent || transactionLock.current) return;
    transactionLock.current = true;
    setPending(true);
    setNotice({ kind: "pending", message: "Patvirtink transakciją MetaMask piniginėje." });

    const provider = new BrowserProvider(wallet.wallet);
    try {
      if ((await provider.getNetwork()).chainId !== BigInt(deployment.chainId)) {
        setNotice({ kind: "error", message: "MetaMask parinktas kitas tinklas. Perjunk į Hardhat Local." });
        return;
      }
      const signer = await provider.getSigner(account);
      const contract = new Contract(deployment.address, deployment.abi, signer);
      const args = action === "buyTicket" ? [{ value: actionsEvent.price }] : action === "validateTicket" ? [attendee] : [];
      const transaction = await contract[action](...args);
      setNotice({ kind: "pending", message: "Transakcija išsiųsta. Laukiama patvirtinimo.", hash: transaction.hash });
      const receipt = await transaction.wait();
      if (!receipt || receipt.status !== 1) throw new Error("Transakcija nepatvirtinta.");
      setNotice({ kind: "success", message: "Transakcija patvirtinta.", hash: receipt.hash });
    } catch (error) {
      setNotice({ kind: "error", message: describeWalletError(error, deployment.abi) });
    } finally {
      provider.destroy();
      transactionLock.current = false;
      refresh();
      setPending(false);
    }
  }

  return {
    wallet, event, deployment, rightNetwork, actionsEvent, readError, notice, pending, refreshing,
    role: roleName(event, account), refresh, transact,
  };
}
