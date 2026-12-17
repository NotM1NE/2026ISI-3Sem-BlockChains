import Image from "next/image";
import { Phase, etherValue } from "../lib/tickets";
import type { EventSnapshot } from "../lib/tickets";
import FlyingCat from "./FlyingCat";
import { contentWidth, mutedText, pill, secondaryButton } from "./styles";

const phases = ["Pardavimas", "Įleidimas", "Baigtas", "Atšauktas"];
const phaseStyles = ["bg-sky-950 text-sky-200", "bg-amber-950 text-amber-200", "bg-emerald-950 text-emerald-200", "bg-red-950 text-red-200"];

type Props = {
  event: EventSnapshot | null;
  error: string;
  onRetry: () => void;
};

function phaseHint(phase: number) {
  switch (phase) {
    case Phase.sales: return "Dalyviai perka bilietus. Organizatorius atidaro įėjimą, kai prasideda renginys.";
    case Phase.admission: return "Kontrolierius patikrina bilietus. Po įėjimo organizatorius užbaigia renginį.";
    case Phase.finished: return "Organizatorius gali atsiimti surinktas įplaukas.";
    case Phase.cancelled: return "Dalyviai gali susigrąžinti mokėjimą už nepanaudotą bilietą.";
    default: return "";
  }
}

export default function EventBanner({ event, error, onRetry }: Props) {
  return (
    <section id="renginys" className="overflow-hidden" aria-labelledby="event-title">
      <div className={contentWidth}>
        <div className="relative isolate flex min-h-62 items-center py-8 sm:min-h-76 sm:py-11 lg:min-h-84">
          <div aria-hidden="true" className="pointer-events-none absolute inset-y-0 -right-5 -left-5 -z-10 overflow-hidden mask-[linear-gradient(to_bottom,black_73%,transparent)] sm:-inset-x-8">
            <Image src="/midi/moon.png" alt="" width={980} height={980} sizes="(max-width: 639px) 280px, (max-width: 1023px) 430px, 530px" priority
              className="absolute -right-27 -bottom-11 h-auto w-70 opacity-45 mask-[linear-gradient(to_right,transparent,black_50%)] sm:-right-16 sm:-bottom-29 sm:w-[27rem] sm:opacity-60 lg:right-0 lg:-bottom-38 lg:w-[33rem]" />
          </div>
          <FlyingCat />

          <div className="min-w-0 max-w-[30rem]">
            {event && <span className={`${pill} ${phaseStyles[event.phase]}`}>{phases[event.phase]}</span>}
            <h1 id="event-title" className={`${event ? "mt-3" : ""} text-[clamp(2.85rem,7vw,5.5rem)] leading-[.94] font-extrabold tracking-[-.035em]`}>
              Uždarymo <span className="block text-link">vakaras</span>
            </h1>
            {event && <p className="mt-4 max-w-[26ch] text-base leading-relaxed text-muted min-[380px]:max-w-[30ch] sm:max-w-[36ch] sm:text-lg lg:text-xl">{phaseHint(event.phase)}</p>}
            {event && event.name !== "MIDI uždarymo vakaras" && <p className="mt-2 text-sm text-muted">Aktyvi sutartis · {event.name}</p>}
            {error && <div className="mt-5 space-y-3 rounded-md bg-red-950/55 p-4 text-red-100" role="alert">
              <p>{error}</p><button className={secondaryButton} onClick={onRetry}>Bandyti dar kartą</button>
            </div>}
            {!event && !error && <p className={`${mutedText} mt-4`} role="status">Kraunami renginio duomenys…</p>}
          </div>
        </div>

        {event && <dl className="grid grid-cols-2 gap-x-5 gap-y-4 pb-2 sm:grid-cols-4 sm:gap-x-6 [&>div]:min-w-0 [&_dd]:mt-1 [&_dd]:text-3xl [&_dd]:leading-none [&_dd]:font-extrabold [&_dd]:[overflow-wrap:anywhere] [&_dt]:text-sm [&_dt]:font-semibold [&_dt]:text-muted sm:[&_dd]:text-4xl">
          <div><dt>Bilieto kaina</dt><dd>{etherValue(event.price)}<small className="ml-1.5 text-[.45em] text-muted">ETH</small></dd></div>
          <div><dt>Liko vietų</dt><dd>{(event.capacity - event.sold).toString()}</dd></div>
          <div><dt>Parduota</dt><dd aria-label={`Parduota ${event.sold} iš ${event.capacity}`}>{event.sold.toString()}<small className="text-[.48em] text-muted"> / {event.capacity.toString()}</small></dd></div>
          <div><dt>Lėšos sutartyje</dt><dd>{etherValue(event.escrow)}<small className="ml-1.5 text-[.45em] text-muted">ETH</small></dd></div>
        </dl>}
      </div>
    </section>
  );
}
