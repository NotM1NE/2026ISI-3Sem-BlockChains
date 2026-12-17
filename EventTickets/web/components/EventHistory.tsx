import { etherValue, shortAddress } from "../lib/tickets";
import type { TicketActivity } from "../lib/tickets";
import { addressText, mutedText, secondaryButton, sectionTitle } from "./styles";

type Props = { activity: TicketActivity[]; refreshing: boolean; onRefresh: () => void };

export default function EventHistory({ activity, refreshing, onRefresh }: Props) {
  return (
    <section id="istorija" className="space-y-4 border-t border-line pt-7 sm:pt-9" aria-label="Renginio istorija">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className={sectionTitle}>Renginio istorija</h2>
        <button className={secondaryButton} disabled={refreshing} onClick={onRefresh}>Atnaujinti duomenis</button>
      </div>
      {activity.length === 0 ? <p className={mutedText}>Patvirtintos renginio transakcijos bus rodomos čia.</p> : (
        <ul className="divide-y divide-line border-t border-line">
          {activity.map((entry) => (
            <li className="grid items-center gap-2 py-4 sm:grid-cols-[minmax(0,1.1fr)_minmax(0,1fr)_auto]" key={entry.id}>
              <span className="text-lg font-semibold">{entry.label}{entry.amount === undefined ? "" : ` · ${etherValue(entry.amount)} ETH`}</span>
              {entry.address ? <code className={addressText}>{entry.address}</code> : <span aria-hidden="true" />}
              <code className="text-sm text-muted" title={entry.hash}>{shortAddress(entry.hash)}</code>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
