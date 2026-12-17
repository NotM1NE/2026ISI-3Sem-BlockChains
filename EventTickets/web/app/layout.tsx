import type { Metadata } from "next";
import localFont from "next/font/local";
import type { ReactNode } from "react";
import Footer from "../components/Footer";
import Header from "../components/Header";
import { TicketAppProvider } from "../context/TicketAppContext";
import "./tailwind.css";

const dosis = localFont({
  src: [
    { path: "./fonts/Dosis-Regular.ttf", weight: "400", style: "normal" },
    { path: "./fonts/Dosis-SemiBold.ttf", weight: "600", style: "normal" },
    { path: "./fonts/Dosis-ExtraBold.ttf", weight: "800", style: "normal" },
  ],
  display: "swap",
});

export const metadata: Metadata = {
  title: "MIDI uždarymo vakaras · Bilietai",
  description: "Renginio bilietų pirkimas ir vienkartinė įėjimo patikra.",
};

export default function RootLayout({ children }: { children: ReactNode }) {
  return (
    <html lang="lt" className="bg-paper [color-scheme:dark]">
      <body className={`${dosis.className} relative min-h-dvh bg-paper text-base text-ink antialiased`}>
        <TicketAppProvider>
          <Header />
          {children}
          <Footer />
        </TicketAppProvider>
      </body>
    </html>
  );
}
