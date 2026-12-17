import { addressText, mutedText, secondaryButton, sectionTitle } from "./styles";

type Props = {
  account: string | null;
  chain: number | null;
  rightNetwork: boolean;
  walletAvailable: boolean;
  walletChecked: boolean;
  hasDeployment: boolean;
  connecting: boolean;
  onSwitchNetwork: () => void;
};

export default function WalletPanel({ account, chain, rightNetwork, walletAvailable, walletChecked, hasDeployment, connecting, onSwitchNetwork }: Props) {
  return (
    <section className="min-w-0 space-y-4 border-t border-line pt-7 md:border-t-0 md:border-l md:pt-0 md:pl-10" aria-label="Piniginės duomenys">
      <h2 className={sectionTitle}>Piniginė</h2>
      {account && <code className={addressText}>{account}</code>}
      {walletChecked && !walletAvailable && <div className="space-y-2">
        <p className={mutedText}>Prisijungimui atidaryk puslapį naršyklėje su MetaMask plėtiniu.</p>
        <a className="font-semibold text-link underline underline-offset-3" href="https://metamask.io/download/" target="_blank" rel="noreferrer">Atsisiųsti MetaMask</a>
      </div>}
      {walletAvailable && !account && <p className={mutedText}>Prijunk piniginę, kad galėtum atlikti veiksmus.</p>}
      {account && <p className="flex items-center gap-2.5 text-base text-muted">
        <span aria-hidden="true" className={`size-2.5 shrink-0 rounded-full ${rightNetwork ? "bg-green-600" : "bg-amber-500"}`} />
        {rightNetwork ? `Hardhat Local · ${chain}` : `Pasirinktas tinklas · ${chain ?? "–"}`}
      </p>}
      {account && hasDeployment && chain !== null && !rightNetwork && <div className="grid gap-2.5">
        <p className={mutedText}>Veiksmams reikia vietinio „Hardhat“ tinklo.</p>
        <button className={`${secondaryButton} justify-self-start`} onClick={onSwitchNetwork} disabled={connecting}>Perjungti į Hardhat</button>
      </div>}
    </section>
  );
}
