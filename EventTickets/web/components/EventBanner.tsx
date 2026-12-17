import Image from "next/image";
import { Phase, etherValue } from "../lib/tickets";
import type { EventSnapshot } from "../lib/tickets";
import { focusRing, mutedText, pill, secondaryButton } from "./styles";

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
    <section id="renginys" className="relative isolate grid min-h-[min(100svh,1000px)] place-items-center overflow-hidden border-b border-line bg-black px-5 pt-30 pb-14 sm:pt-35" aria-label="Renginio informacija">
      <div aria-hidden="true" className="pointer-events-none absolute inset-0 -z-10 overflow-hidden [background:radial-gradient(ellipse_at_66%_64%,#031623_0%,#020a10_37%,transparent_69%)]">
        <Image src="/midi/moon.png" alt="" width={980} height={980} sizes="(max-width: 640px) 350px, 760px" priority
          className="absolute -right-40 bottom-2 w-[350px] opacity-30 mask-[linear-gradient(to_right,transparent_0%,black_58%)] sm:-right-48 sm:bottom-4 sm:w-[min(62vw,760px)] sm:opacity-45" />
        <Image src="/midi/kosmonautas.svg" alt="" width={200} height={200} unoptimized
          className="absolute top-[14%] right-3 h-auto w-[86px] sm:top-[31%] sm:right-[5%] sm:w-[clamp(128px,13vw,205px)]" />
      </div>

      <div className="mx-auto w-full max-w-[700px] text-center">
        <Image src="/midi/logo.png" alt="MIDI" width={102} height={106} priority
          className="mx-auto h-auto w-17 sm:w-23" />
        <h1 className="mt-6 text-[clamp(3.35rem,7.5vw,5.5rem)] leading-[.94] font-extrabold tracking-[-.037em]">
          Uždarymo <span className="block text-action">vakaras</span>
        </h1>
        {event && <p className="mx-auto mt-5 max-w-lg text-lg leading-relaxed text-muted sm:text-xl">{phaseHint(event.phase)}</p>}
        {event && event.name !== "MIDI uždarymo vakaras" && <p className="mt-2 text-sm text-muted">Aktyvi sutartis · {event.name}</p>}

        {event && <div className="relative mx-auto mt-8 max-w-[620px]">
          <span className={`${pill} ${phaseStyles[event.phase]}`}>{phases[event.phase]}</span>
          <Image src="/midi/sleepy.svg" alt="" width={172} height={172} unoptimized
            className="pointer-events-none absolute -top-8 -left-3 h-auto w-20 sm:-top-8 sm:-left-32 sm:w-[172px]" />
          <dl className="mt-4 grid grid-cols-2 gap-4 border-t border-white/17 pt-5 sm:grid-cols-4 [&_dd]:text-4xl [&_dd]:leading-none [&_dd]:font-extrabold [&_dt]:mt-2 [&_dt]:text-xs [&_dt]:font-semibold [&_dt]:tracking-[.11em] [&_dt]:text-muted [&_dt]:uppercase sm:[&_dd]:text-5xl">
            <div className="flex flex-col-reverse"><dt>Bilieto kaina</dt><dd>{etherValue(event.price)}<small className="ml-1 text-[.4em]">ETH</small></dd></div>
            <div className="flex flex-col-reverse"><dt>Liko vietų</dt><dd>{(event.capacity - event.sold).toString()}</dd></div>
            <div className="flex flex-col-reverse"><dt>Parduota</dt><dd aria-label={`Parduota ${event.sold} iš ${event.capacity}`}>{event.sold.toString()}<small className="text-[.46em] text-muted"> / {event.capacity.toString()}</small></dd></div>
            <div className="flex flex-col-reverse"><dt>Lėšos sutartyje</dt><dd>{etherValue(event.escrow)}<small className="ml-1 text-[.4em]">ETH</small></dd></div>
          </dl>
          <a className={`mt-8 inline-flex min-h-12 items-center rounded-md bg-action px-6 py-3 text-base font-extrabold text-white hover:bg-[#00679f] ${focusRing}`} href="#veiksmai">Prie bilietų veiksmų</a>
        </div>}
        {error && <div className="mx-auto mt-7 max-w-lg space-y-3 rounded-md bg-red-950/45 p-4 text-red-100" role="alert">
          <p>{error}</p><button className={secondaryButton} onClick={onRetry}>Bandyti dar kartą</button>
        </div>}
        {!event && !error && <p className={`${mutedText} mt-7`} role="status">Kraunami renginio duomenys…</p>}
      </div>
    </section>
  );
}
