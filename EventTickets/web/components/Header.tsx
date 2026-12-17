"use client";

import Image from "next/image";
import { useTicketAppContext } from "../context/TicketAppContext";
import { shortAddress } from "../lib/tickets";
import { focusRing, pill, secondaryButton } from "./styles";

export default function Header() {
  const { wallet } = useTicketAppContext();
  const { account, connecting, connect } = wallet;

  return (
    <header className="absolute inset-x-0 top-0 z-10 border-b border-white/20 bg-black/90">
      <div className="mx-auto flex min-h-17 max-w-[1740px] items-center justify-between gap-3 px-5 sm:px-10">
        <a href="#renginys" className={`flex items-center gap-3 ${focusRing}`}>
          <Image src="/midi/logo.png" alt="MIDI" width={42} height={44} className="h-10 w-auto" />
          <span className="grid gap-0.5 text-xs leading-tight font-extrabold tracking-[.13em] uppercase">
            <span className="text-link">MIDI</span><span>Bilietų kasa</span>
          </span>
        </a>
        {account ? <span className={`${pill} bg-raised font-mono`} title={account}>{shortAddress(account)}</span>
          : wallet.wallet && <button className={secondaryButton} onClick={connect} disabled={connecting}>
            {connecting ? "Jungiama…" : "Prijungti MetaMask"}
          </button>}
      </div>
    </header>
  );
}
