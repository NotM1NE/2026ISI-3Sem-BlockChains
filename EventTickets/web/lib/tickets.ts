import { Contract, Interface, JsonRpcProvider, formatEther, getAddress, isAddress } from "ethers";
import type { Eip1193Provider, InterfaceAbi } from "ethers";

export const Phase = { sales: 0, admission: 1, finished: 2, cancelled: 3 } as const;
export const Ticket = { none: 0, active: 1, used: 2, refunded: 3 } as const;

export type Deployment = {
  address: string;
  chainId: number;
  rpcUrl: string;
  abi: InterfaceAbi;
};

export type TicketActivity = {
  id: string;
  label: string;
  address?: string;
  amount?: bigint;
  hash: string;
};

export type EventSnapshot = {
  name: string;
  organizer: string;
  validator: string;
  price: bigint;
  capacity: bigint;
  sold: bigint;
  escrow: bigint;
  phase: number;
  ticket: number;
  account: string | null;
  activeTickets: string[];
  activity: TicketActivity[];
};

export type Action = "buyTicket" | "openAdmission" | "validateTicket" | "finishEvent"
  | "cancelEvent" | "claimRefund" | "withdrawProceeds";

export type Notice = { kind: "pending" | "success" | "error"; message: string; hash?: string };

export function shortAddress(address: string) {
  return `${address.slice(0, 6)}…${address.slice(-4)}`;
}

export function etherValue(value: bigint) {
  return formatEther(value).replace(/\.0$/, "").replace(".", ",");
}

type WalletListener = (value: unknown) => void;

export interface MetaMaskProvider extends Eip1193Provider {
  isMetaMask?: boolean;
  providers?: MetaMaskProvider[];
  on(event: string, listener: WalletListener): void;
  removeListener(event: string, listener: WalletListener): void;
}

export function findMetaMask() {
  const provider = (window as Window & { ethereum?: MetaMaskProvider }).ethereum;
  return provider?.providers?.find(({ isMetaMask }) => isMetaMask)
    ?? (provider?.isMetaMask ? provider : null);
}

export function activeAddress(accounts: unknown) {
  if (!Array.isArray(accounts) || typeof accounts[0] !== "string" || !isAddress(accounts[0])) {
    return null;
  }
  return getAddress(accounts[0]);
}

export function chainNumber(value: unknown) {
  return typeof value === "string" && /^0x[0-9a-f]+$/i.test(value) ? Number(value) : null;
}

export async function loadDeployment(): Promise<Deployment> {
  const response = await fetch("/deployment.json", { cache: "no-store" });
  if (!response.ok) {
    throw new Error("Sutartis dar nenustatyta. EventTickets kataloge paleisk npm.cmd run deploy.");
  }
  const deployment = await response.json() as Deployment;
  if (!isAddress(deployment.address) || !Number.isSafeInteger(deployment.chainId) || !Array.isArray(deployment.abi)) {
    throw new Error("Diegimo failas netinkamas. Pakartok npm.cmd run deploy.");
  }
  return deployment;
}

export async function readEvent(deployment: Deployment, account: string | null): Promise<EventSnapshot> {
  const provider = new JsonRpcProvider(deployment.rpcUrl, deployment.chainId, {
    staticNetwork: true,
    cacheTimeout: -1,
  });

  try {
    const blockTag = await provider.getBlockNumber().catch(() => {
      throw new Error("Vietinis Ethereum tinklas neatsako. EventTickets kataloge paleisk npm.cmd run node.");
    });
    if (await provider.getCode(deployment.address, blockTag) === "0x") {
      throw new Error("Sutarties šiame tinkle nėra. Pakartok npm.cmd run deploy.");
    }

    const contract = new Contract(deployment.address, deployment.abi, provider);
    const atBlock = { blockTag };
    const [name, organizer, validator, price, capacity, sold, escrow, phase, ticket, logs] = await Promise.all([
      contract.eventName(atBlock), contract.organizer(atBlock), contract.validator(atBlock),
      contract.ticketPrice(atBlock), contract.capacity(atBlock), contract.ticketsSold(atBlock),
      contract.escrow(atBlock), contract.phase(atBlock),
      account ? contract.tickets(account, atBlock) : Ticket.none,
      provider.getLogs({ address: deployment.address, fromBlock: 0, toBlock: blockTag }),
    ]);

    const activeTickets = new Set<string>();
    const activity: TicketActivity[] = [];
    const phaseChanges = ["Prasidėjo prekyba", "Atidarytas įėjimas", "Renginys užbaigtas", "Renginys atšauktas"];

    for (const log of logs.sort((left, right) => left.blockNumber - right.blockNumber || left.index - right.index)) {
      const entry = contract.interface.parseLog(log);
      const details = { id: `${log.transactionHash}-${log.index}`, hash: log.transactionHash };
      if (entry?.name === "TicketPurchased") {
        activeTickets.add(entry.args.attendee);
        activity.push({ ...details, label: "Bilietas nupirktas", address: entry.args.attendee, amount: entry.args.price });
      } else if (entry?.name === "TicketValidated") {
        activeTickets.delete(entry.args.attendee);
        activity.push({ ...details, label: "Įėjimas patvirtintas", address: entry.args.attendee });
      } else if (entry?.name === "TicketRefunded") {
        activeTickets.delete(entry.args.attendee);
        activity.push({ ...details, label: "Mokėjimas grąžintas", address: entry.args.attendee, amount: entry.args.amount });
      } else if (entry?.name === "ProceedsWithdrawn") {
        activity.push({ ...details, label: "Įplaukos atsiimtos", address: entry.args.organizer, amount: entry.args.amount });
      } else if (entry?.name === "PhaseChanged") {
        activity.push({ ...details, label: phaseChanges[Number(entry.args.phase)] });
      }
    }

    return {
      name, organizer, validator, price, capacity, sold, escrow, phase: Number(phase), ticket: Number(ticket),
      account, activeTickets: [...activeTickets], activity: activity.slice(-8).reverse(),
    };
  } finally {
    provider.destroy();
  }
}

const contractErrors: Readonly<Record<string, string>> = {
  OrganizerOnly: "Šį veiksmą gali atlikti tik organizatorius.",
  ValidatorOnly: "Bilietą gali tikrinti tik paskirtas kontrolierius.",
  WrongPhase: "Dabartinėje renginio būsenoje šis veiksmas neleidžiamas.",
  WrongTicket: "Bilieto būsena netinka. Patikrink adresą ir ar bilietas jau panaudotas.",
  StaffCannotBuy: "Organizatorius ir kontrolierius bilieto įsigyti negali.",
  WrongPrice: "Sutartis atmetė netikslią bilieto kainą.",
  SoldOut: "Visi bilietai parduoti.",
  NoProceeds: "Įplaukų atsiimti nebėra.",
  PaymentFailed: "Sutartis negalėjo pervesti mokėjimo.",
};

type WalletError = {
  code?: number | string;
  message?: string;
  shortMessage?: string;
  data?: string | { data?: string; originalError?: WalletError };
  info?: { error?: WalletError };
};

export function walletErrorCode(error: unknown) {
  const details = error as WalletError | null;
  const data = details?.data;
  return (typeof data === "object" && data?.originalError?.code)
    || details?.info?.error?.code || details?.code;
}

export function describeWalletError(error: unknown, abi?: InterfaceAbi) {
  const code = walletErrorCode(error);
  if (code === 4001 || code === "ACTION_REJECTED") return "Veiksmą atmetei MetaMask piniginėje.";
  if (code === -32002) return "MetaMask jau laukia atsakymo. Atidaryk piniginę ir patvirtink arba atmesk veiksmą.";
  if (code === "INSUFFICIENT_FUNDS") return "Paskyroje trūksta testinio ETH.";

  const details = error as WalletError | null;
  const rpcError = details?.info?.error;
  const messages = [rpcError, details].flatMap((entry) => {
    const data = entry?.data;
    return [entry?.message, entry?.shortMessage, typeof data === "object" ? data?.originalError?.message : undefined];
  }).filter((message) => typeof message === "string").join("\n");

  if (/\bnonce too high\b/i.test(messages)) {
    const expected = messages.match(/\bexpected nonce (?:to be )?(\d+)\b/i)?.[1];
    if (expected !== undefined) {
      return `Vietinis tinklas laukia nonce ${expected}. Pakartok veiksmą ir MetaMask transakcijos lange įrašyk šį skaičių į „Custom nonce“.`;
    }
    return "MetaMask parinko per didelį transakcijos numerį (nonce). Jei perkrovei vietinį tinklą, patikrink piniginės transakcijų istoriją.";
  }

  if (abi) {
    for (const data of [details?.data, rpcError?.data]) {
      const hex = typeof data === "string" ? data : data?.data;
      if (!hex) continue;
      try {
        const decoded = new Interface(abi).parseError(hex);
        if (decoded && contractErrors[decoded.name]) return contractErrors[decoded.name];
      } catch {
        // The RPC can return data unrelated to a contract error.
      }
    }
  }
  return "Veiksmas nepavyko. Patikrink paskyrą, tinklą ir renginio būseną.";
}
