import { isAddress } from "ethers";
import { useState } from "react";
import { Phase, Ticket, etherValue } from "../lib/tickets";
import type { Action, EventSnapshot, Notice } from "../lib/tickets";
import { addressText, dangerButton, focusRing, mutedText, pill, primaryButton, sectionTitle } from "./styles";

const ticketLabels = ["Bilieto nėra", "Aktyvus", "Panaudotas", "Grąžintas"];
const noticeStyles = {
  pending: "border border-sky-900 bg-sky-950/45 text-sky-100",
  success: "border border-emerald-900 bg-emerald-950/45 text-emerald-100",
  error: "border border-red-900 bg-red-950/45 text-red-100",
};

type Props = {
  event: EventSnapshot;
  disabled: boolean;
  onAction: (action: Action, attendee?: string) => void;
};

function ValidateTicket({ disabled, onAction, activeTickets }: Pick<Props, "disabled" | "onAction"> & { activeTickets: string[] }) {
  const [address, setAddress] = useState("");
  const attendee = address.trim();
  const valid = isAddress(attendee);

  return (
    <form className="grid gap-2.5" onSubmit={(submit) => {
      submit.preventDefault();
      if (valid && !disabled) onAction("validateTicket", attendee);
    }}>
      {activeTickets.length > 0 && (
        <div className="grid gap-1.5">
          <label htmlFor="active-ticket" className="text-sm font-semibold">Aktyvūs bilietai</label>
          <select id="active-ticket" className={`min-h-[42px] min-w-0 rounded-md border border-line bg-raised px-3 text-sm ${focusRing}`}
            value={activeTickets.includes(attendee) ? attendee : ""} onChange={(change) => setAddress(change.target.value)}>
            <option value="">Pasirink dalyvį</option>
            {activeTickets.map((address) => <option key={address} value={address}>{address}</option>)}
          </select>
        </div>
      )}
      <label htmlFor="attendee" className="text-base font-semibold">Dalyvio piniginės adresas</label>
      <input id="attendee" placeholder="0x…" autoComplete="off" spellCheck={false}
        className={`min-h-[42px] min-w-0 w-full rounded-md border border-line bg-raised px-3 py-2 font-mono text-sm placeholder:text-muted ${focusRing}`}
        value={address} onChange={(change) => setAddress(change.target.value)} />
      <button className={primaryButton} disabled={disabled || !valid}>Patvirtinti įėjimą</button>
    </form>
  );
}

function TicketControls({ event, disabled, onAction }: Props) {
  const { phase, account, organizer, validator, ticket, price, sold, capacity, escrow } = event;

  if (account === organizer) {
    if (phase === Phase.sales) {
      return (
        <div className="grid gap-2.5 sm:grid-cols-2">
          <button className={primaryButton} disabled={disabled} onClick={() => onAction("openAdmission")}>Atidaryti įėjimą</button>
          <button className={dangerButton} disabled={disabled} onClick={() => onAction("cancelEvent")}>Atšaukti renginį</button>
        </div>
      );
    }
    if (phase === Phase.admission) {
      return <button className={primaryButton} disabled={disabled} onClick={() => onAction("finishEvent")}>Užbaigti renginį</button>;
    }
    if (phase === Phase.finished && escrow > 0n) {
      return <button className={primaryButton} disabled={disabled} onClick={() => onAction("withdrawProceeds")}>Atsiimti įplaukas</button>;
    }
    return <p className={mutedText}>{phase === Phase.cancelled ? "Dalyviai gali atsiimti sumokėtą kainą." : "Įplaukų atsiimti nebėra."}</p>;
  }

  if (account === validator) {
    return phase === Phase.admission
      ? <ValidateTicket disabled={disabled} onAction={onAction} activeTickets={event.activeTickets} />
      : <p className={mutedText}>Pirma dalyvis nusiperka bilietą, tada organizatorius atidaro įėjimą.</p>;
  }

  return (
    <div className="grid gap-2.5">
      <p className="flex flex-wrap justify-between gap-2 text-base text-muted">Bilieto būsena <strong className="text-ink">{ticketLabels[ticket]}</strong></p>
      {phase === Phase.sales && ticket === Ticket.none && (
        sold < capacity
          ? <button className={primaryButton} disabled={disabled} onClick={() => onAction("buyTicket")}>Pirkti bilietą · {etherValue(price)} ETH</button>
          : <p className={mutedText}>Visi bilietai parduoti.</p>
      )}
      {phase === Phase.cancelled && ticket === Ticket.active && (
        <button className={primaryButton} disabled={disabled} onClick={() => onAction("claimRefund")}>Susigrąžinti mokėjimą</button>
      )}
    </div>
  );
}

type PanelProps = Omit<Props, "event"> & { event: EventSnapshot | null; role: string | null; notice: Notice | null };

export default function TicketActions({ event, role, notice, disabled, onAction }: PanelProps) {
  return (
    <section className="min-w-0 space-y-4" aria-label="Paskyros veiksmai">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className={sectionTitle}>Veiksmai</h2>{role && <span className={`${pill} bg-raised`}>{role}</span>}
      </div>
      {event ? <TicketControls key={event.account} event={event} disabled={disabled} onAction={onAction} />
        : <p className={mutedText}>Veiksmai rodomi prisijungus prie Hardhat tinklo.</p>}
      {notice && <div className={`space-y-2 rounded-md p-4 leading-relaxed ${noticeStyles[notice.kind]}`} role={notice.kind === "error" ? "alert" : "status"}>
        <p>{notice.message}</p>{notice.hash && <code className={addressText}>{notice.hash}</code>}
      </div>}
    </section>
  );
}
