"""Local regtest RPC through Bitcoin Core's official CLI."""

import argparse
from decimal import Decimal
import json
from pathlib import Path
import subprocess
import sys


class RpcError(RuntimeError):
    pass


class RpcClient:
    def __init__(self, executable, data_directory, port):
        self.command = [
            str(executable), "-regtest", f"-datadir={Path(data_directory).resolve()}",
            "-rpcconnect=127.0.0.1", f"-rpcport={port}",
        ]

    def call(self, method, *arguments, wallet=None, named=False):
        command = self.command.copy()
        if wallet is not None:
            command.append(f"-rpcwallet={wallet}")
        if named:
            command.append("-named")

        command.extend((method, *map(str, arguments)))
        try:
            process = subprocess.run(
                command, capture_output=True, text=True, encoding="utf-8",
                errors="replace", timeout=30, check=False,
            )
        except subprocess.TimeoutExpired as error:
            raise RpcError(f"{method}: node did not respond within 30 seconds.") from error
        except OSError as error:
            raise RpcError(f"{method}: could not run bitcoin-cli: {error}") from error

        if process.returncode:
            raise RpcError(f"{method}: {process.stderr.strip() or process.stdout.strip()}")

        output = process.stdout.strip()
        if not output:
            return None

        # bitcoin-cli prints string results directly.
        if output[0] in "[{" or output in ("null", "true", "false") or len(output) < 20:
            try:
                return json.loads(output, parse_float=Decimal)
            except json.JSONDecodeError:
                pass

        return output

    def chain_info(self):
        info = self.call("getblockchaininfo")
        if info["chain"] != "regtest":
            raise RpcError("This lab requires a regtest node.")
        return info


def command_parser(description):
    parser = argparse.ArgumentParser(description=description)
    parser.add_argument("--bitcoin-cli", default="bitcoin-cli")
    parser.add_argument("--datadir", default="node-data", type=Path)
    parser.add_argument("--rpc-port", default=18443, type=int)
    return parser


def connect(args):
    rpc = RpcClient(args.bitcoin_cli, args.datadir, args.rpc_port)
    rpc.chain_info()
    return rpc


def json_text(value):
    def encode_decimal(item):
        if not isinstance(item, Decimal):
            raise TypeError(f"Cannot serialize {type(item).__name__}.")
        return str(item)

    return json.dumps(value, indent=2, default=encode_decimal, ensure_ascii=False)


def save_json(directory, name, value):
    directory.mkdir(parents=True, exist_ok=True)
    (directory / name).write_text(json_text(value) + "\n", encoding="utf-8")


def load_json(path):
    return json.loads(path.read_text(encoding="utf-8"), parse_float=Decimal)


def satoshis(amount):
    exact = Decimal(amount) * 100_000_000
    if exact != exact.to_integral_value():
        raise ValueError(f"BTC value cannot be expressed as whole satoshis: {amount}")
    return int(exact)


def run_command(main):
    try:
        main()
    except (RpcError, OSError, ValueError, KeyError) as error:
        print(f"Error: {error}", file=sys.stderr)
        raise SystemExit(1) from error
