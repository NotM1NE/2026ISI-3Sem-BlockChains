"use client";

import { useTicketAppContext } from "../context/TicketAppContext";
import { addressText, contentWidth, sectionTitle } from "./styles";

export default function Footer() {
  const { event, deployment } = useTicketAppContext();
  if (!event || !deployment) return null;

  return (
    <footer className="border-t border-line">
      <div className={`${contentWidth} py-7 sm:py-8`}>
        <h2 className={sectionTitle}>Sutarties ir tinklo duomenys</h2>
        <dl className="mt-5 grid gap-x-8 gap-y-4 sm:grid-cols-2 [&_dt]:mb-1 [&_dt]:text-sm [&_dt]:font-semibold [&_dt]:text-muted">
          <div><dt>Sutartis</dt><dd><code className={addressText}>{deployment.address}</code></dd></div>
          <div><dt>Organizatorius</dt><dd><code className={addressText}>{event.organizer}</code></dd></div>
          <div><dt>Kontrolierius</dt><dd><code className={addressText}>{event.validator}</code></dd></div>
          <div><dt>Vietinis tinklas</dt><dd className="text-sm [overflow-wrap:anywhere] text-muted">{deployment.rpcUrl} · ID {deployment.chainId}</dd></div>
        </dl>
      </div>
    </footer>
  );
}
