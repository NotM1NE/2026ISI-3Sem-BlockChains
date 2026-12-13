"""Start a local node and record one 1 BTC payment before and after confirmation."""

from datetime import datetime, timezone
from pathlib import Path
import subprocess
import sys
import time

from rpc_client import RpcClient, RpcError, command_parser, json_text, run_command, save_json


def start_or_connect(args):
    args.datadir.mkdir(parents=True, exist_ok=True)
    rpc = RpcClient(args.bitcoin_cli, args.datadir, args.rpc_port)
    try:
        return rpc, rpc.chain_info()
    except RpcError:
        pass

    if (args.datadir / "regtest" / ".cookie").exists():
        node = None
    else:
        command = [
            args.bitcoind, "-regtest", f"-datadir={args.datadir.resolve()}",
            "-server=1", "-listen=0", "-connect=0", "-dnsseed=0",
            "-rpcbind=127.0.0.1", f"-rpcport={args.rpc_port}",
        ]
        options = {"creationflags": subprocess.CREATE_NO_WINDOW} if sys.platform == "win32" else {"start_new_session": True}
        with (args.datadir / "node-console.log").open("ab") as log:
            node = subprocess.Popen(command, stdout=log, stderr=subprocess.STDOUT, **options)

    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        if node is not None and node.poll() is not None:
            raise RpcError(f"bitcoind exited. Inspect {args.datadir / 'node-console.log'}.")
        try:
            return rpc, rpc.chain_info()
        except RpcError:
            time.sleep(0.5)

    raise RpcError(f"regtest did not start. Inspect {args.datadir / 'regtest' / 'debug.log'}.")


def open_wallet(rpc, name):
    if name in rpc.call("listwallets"):
        return
    existing = rpc.call("listwalletdir")["wallets"]
    if any(wallet["name"] == name for wallet in existing):
        rpc.call("loadwallet", name)
    else:
        rpc.call("createwallet", f"wallet_name={name}", "load_on_startup=true", named=True)


def wallet_status(rpc, txid):
    transaction = rpc.call("gettransaction", txid, wallet="student")
    pool = rpc.call("getrawmempool")
    return {
        "confirmations": transaction["confirmations"],
        "in_mempool": txid in pool,
        "mempool_count": len(pool),
    }


def main():
    parser = command_parser(__doc__)
    parser.add_argument("--bitcoind", default="bitcoind")
    parser.add_argument("--evidence", default=Path("local-evidence"), type=Path)
    args = parser.parse_args()
    rpc, initial_chain = start_or_connect(args)
    if initial_chain["blocks"] != 0:
        raise RpcError("Use a fresh data directory for a new lab run. Existing evidence can be reused.")

    initial = {
        "observed_at": datetime.now(timezone.utc).isoformat(),
        "chain": initial_chain,
        "network": rpc.call("getnetworkinfo"),
        "connections": rpc.call("getconnectioncount"),
    }
    open_wallet(rpc, "MIF")
    open_wallet(rpc, "student")

    miner = rpc.call("getnewaddress", "mining", "bech32", wallet="MIF")
    recipient = rpc.call("getnewaddress", "payment", "bech32", wallet="student")
    rpc.call("generatetoaddress", 101, miner)
    miner_balances = rpc.call("getbalances", wallet="MIF")
    unspent = rpc.call("listunspent", wallet="MIF")
    prevouts = [
        {"txid": item["txid"], "vout": item["vout"], "amount": item["amount"]}
        for item in unspent
    ]
    save_json(args.evidence, "prevouts.json", prevouts)

    txid = rpc.call(
        "sendtoaddress", f"address={recipient}", "amount=1", "fee_rate=2",
        wallet="MIF", named=True,
    )
    before = wallet_status(rpc, txid)
    blockhash = rpc.call("generatetoaddress", 1, miner)[0]
    after = wallet_status(rpc, txid)

    if before["confirmations"] != 0 or not before["in_mempool"]:
        raise RpcError("Payment was not observed in the mempool before mining.")
    if after["confirmations"] < 1 or after["in_mempool"]:
        raise RpcError("Payment was not observed as confirmed after mining.")

    evidence = {
        "initial_node": initial,
        "miner_balances_after_101_blocks": miner_balances,
        "recipient": recipient,
        "txid": txid,
        "blockhash": blockhash,
        "before": before,
        "after": after,
        "raw_payment": rpc.call("getrawtransaction", txid, "false", blockhash),
    }
    save_json(args.evidence, "lab.json", evidence)
    print(json_text({"txid": txid, "blockhash": blockhash, "before": before, "after": after}))


if __name__ == "__main__":
    run_command(main)
