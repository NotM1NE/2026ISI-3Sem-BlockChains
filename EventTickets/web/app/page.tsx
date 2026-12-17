"use client";

import EventBanner from "../components/EventBanner";
import EventHistory from "../components/EventHistory";
import TicketActions from "../components/TicketActions";
import WalletPanel from "../components/WalletPanel";
import { useTicketAppContext } from "../context/TicketAppContext";

export default function Home() {
  const app = useTicketAppContext();
  const { event, deployment, wallet, refreshing } = app;

  return (
    <main>
      <EventBanner event={event} error={app.readError} onRetry={app.refresh} />

      <div id="veiksmai" className="mx-auto max-w-6xl space-y-9 px-5 py-10 sm:px-8 sm:py-14">
        <div className="grid items-start gap-8 md:grid-cols-[minmax(0,1.25fr)_minmax(0,1fr)] md:gap-10">
          <TicketActions event={app.actionsEvent} role={app.role} notice={app.notice} disabled={app.pending || refreshing} onAction={app.transact} />
          <WalletPanel account={wallet.account} chain={wallet.chain} rightNetwork={app.rightNetwork}
            walletAvailable={wallet.wallet !== null} walletChecked={wallet.walletChecked}
            hasDeployment={deployment !== null} connecting={wallet.connecting}
            onSwitchNetwork={() => { if (deployment) void wallet.switchNetwork(deployment); }} />
        </div>

        {event && <EventHistory activity={event.activity} refreshing={refreshing} onRefresh={app.refresh} />}
      </div>
    </main>
  );
}
