"""Report the connected node's network, version and chain status."""

from datetime import datetime, timezone

from rpc_client import command_parser, connect, json_text, run_command


def main():
    rpc = connect(command_parser(__doc__).parse_args())
    chain = rpc.chain_info()
    network = rpc.call("getnetworkinfo")
    print(json_text({
        "observed_at": datetime.now(timezone.utc).isoformat(),
        "chain": chain["chain"],
        "blocks": chain["blocks"],
        "headers": chain["headers"],
        "initialblockdownload": chain["initialblockdownload"],
        "version": network["version"],
        "connections": rpc.call("getconnectioncount"),
    }))


if __name__ == "__main__":
    run_command(main)
