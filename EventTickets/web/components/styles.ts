export const contentWidth = "mx-auto w-full max-w-6xl px-5 sm:px-8";
export const focusRing = "focus-visible:outline-2 focus-visible:outline-offset-3 focus-visible:outline-blue-500";

const button = `inline-flex min-h-11 cursor-pointer items-center justify-center rounded-md border px-4 py-2.5 text-center font-semibold leading-tight disabled:cursor-default disabled:opacity-55 ${focusRing}`;

export const primaryButton = `${button} min-h-13 w-full border-transparent bg-action text-lg text-white enabled:hover:bg-[#00679f]`;
export const secondaryButton = `${button} border-line bg-raised text-ink enabled:hover:bg-line`;
export const dangerButton = `${button} border-red-900/80 bg-red-950/25 text-lg text-red-200 enabled:hover:bg-red-950/60`;

export const sectionTitle = "text-2xl font-extrabold leading-tight sm:text-[1.65rem]";
export const addressText = "block [overflow-wrap:anywhere] font-mono text-sm leading-relaxed text-ink";
export const mutedText = "text-base leading-relaxed text-muted sm:text-lg";
export const pill = "inline-flex items-center gap-2 rounded-md px-2.5 py-1 text-sm font-semibold";
