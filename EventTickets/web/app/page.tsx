"use client";

import EventBanner from "../components/EventBanner";
import EventHistory from "../components/EventHistory";
import TicketActions from "../components/TicketActions";
import WalletPanel from "../components/WalletPanel";
import { contentWidth } from "../components/styles";
import { useTicketAppContext } from "../context/TicketAppContext";

export default function Home() {
  const app = useTicketAppContext();
  const { event, deployment, wallet, refreshing } = app;

  return (
    <main className="bg-[radial-gradient(ellipse_70rem_34rem_at_78%_0%,#0d2332,transparent)]">
      <EventBanner event={event} error={app.readError} onRetry={app.refresh} />

      <div id="veiksmai" className={`${contentWidth} space-y-7 py-7 sm:space-y-8 sm:py-8`}>
        <div className="grid gap-6 md:grid-cols-[minmax(0,1.35fr)_minmax(0,1fr)] md:gap-8">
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
