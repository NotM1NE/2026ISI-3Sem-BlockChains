import { useEffect, useState } from "react";
import { activeAddress, chainNumber, describeWalletError, findMetaMask, walletErrorCode } from "../lib/tickets";
import type { Deployment, MetaMaskProvider, Notice } from "../lib/tickets";

export function useWallet(setNotice: (notice: Notice | null) => void) {
  const [wallet, setWallet] = useState<MetaMaskProvider | null>(null);
  const [walletChecked, setWalletChecked] = useState(false);
  const [account, setAccount] = useState<string | null>(null);
  const [chain, setChain] = useState<number | null>(null);
  const [connecting, setConnecting] = useState(false);

  useEffect(() => {
    function detectWallet() {
      setWallet(findMetaMask());
      setWalletChecked(true);
    }
    detectWallet();
    window.addEventListener("ethereum#initialized", detectWallet);
    return () => window.removeEventListener("ethereum#initialized", detectWallet);
  }, []);

  useEffect(() => {
    if (!wallet) return;
    let active = true;
    let accountsChanged = false;
    let chainChanged = false;

    function onAccounts(value: unknown) {
      accountsChanged = true;
      setAccount(activeAddress(value));
    }
    function onChain(value: unknown) {
      chainChanged = true;
      setChain(chainNumber(value));
    }
    wallet.on("accountsChanged", onAccounts);
    wallet.on("chainChanged", onChain);

    void Promise.allSettled([
      wallet.request({ method: "eth_accounts" }), wallet.request({ method: "eth_chainId" }),
    ]).then(([accounts, network]) => {
      if (!active) return;
      if (!accountsChanged && accounts.status === "fulfilled") setAccount(activeAddress(accounts.value));
      if (!chainChanged && network.status === "fulfilled") setChain(chainNumber(network.value));
    });

    return () => {
      active = false;
      wallet.removeListener("accountsChanged", onAccounts);
      wallet.removeListener("chainChanged", onChain);
    };
  }, [wallet]);

  async function connect() {
    if (!wallet) return;
    setConnecting(true);
    setNotice(null);
    try {
      const accounts = await wallet.request({ method: "eth_requestAccounts" });
      setAccount(activeAddress(accounts));
      setChain(chainNumber(await wallet.request({ method: "eth_chainId" })));
    } catch (error) {
      setNotice({ kind: "error", message: describeWalletError(error) });
    } finally {
      setConnecting(false);
    }
  }

  async function switchNetwork(deployment: Deployment) {
    if (!wallet) return;
    const chainId = `0x${deployment.chainId.toString(16)}`;
    setConnecting(true);
    setNotice(null);
    try {
      try {
        await wallet.request({ method: "wallet_switchEthereumChain", params: [{ chainId }] });
      } catch (error) {
        if (walletErrorCode(error) !== 4902) throw error;
        await wallet.request({ method: "wallet_addEthereumChain", params: [{
          chainId,
          chainName: "Hardhat Local",
          nativeCurrency: { name: "Ether", symbol: "ETH", decimals: 18 },
          rpcUrls: [deployment.rpcUrl],
        }] });
      }
      setChain(chainNumber(await wallet.request({ method: "eth_chainId" })));
    } catch (error) {
      setNotice({ kind: "error", message: walletErrorCode(error) === 4001
        ? describeWalletError(error)
        : "MetaMask tinklo nepakeitė. Pridėk Hardhat Local su RPC adresu ir grandinės ID, rodomais puslapyje." });
    } finally {
      setConnecting(false);
    }
  }

  return { wallet, walletChecked, account, chain, connecting, connect, switchNetwork };
}
