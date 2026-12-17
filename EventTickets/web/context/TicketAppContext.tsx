"use client";

import { createContext, useContext } from "react";
import type { ReactNode } from "react";
import { useTicketApp } from "../hooks/use-ticket-app";

const TicketAppContext = createContext<ReturnType<typeof useTicketApp> | null>(null);

export function TicketAppProvider({ children }: { children: ReactNode }) {
  const app = useTicketApp();
  return <TicketAppContext.Provider value={app}>{children}</TicketAppContext.Provider>;
}

export function useTicketAppContext() {
  const app = useContext(TicketAppContext);
  if (!app) throw new Error("useTicketAppContext requires TicketAppProvider");
  return app;
}
