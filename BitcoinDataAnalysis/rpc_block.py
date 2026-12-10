"""Sum a block's outputs and independently serialize and hash its header."""

from pathlib import Path

from bitcoin_format import block_header, displayed_hash
from rpc_client import command_parser, connect, json_text, load_json, run_command, satoshis


def main():
    parser = command_parser(__doc__)
    parser.add_argument("--evidence", default="evidence", type=Path)
    args = parser.parse_args()
    rpc = connect(args)
    lab = load_json(args.evidence / "lab.json")
    blockhash = lab["blockhash"]

    block = rpc.call("getblock", blockhash, 2)
    header = rpc.call("getblockheader", blockhash, "true")
    raw_from_node = rpc.call("getblockheader", blockhash, "false")
    raw = block_header(header)
    calculated = displayed_hash(raw)
    if len(raw) != 80 or raw.hex() != raw_from_node or calculated != blockhash:
        raise ValueError("Independently serialized block header differs from the node.")

    changed_nonce = (header["nonce"] + 1) & 0xFFFFFFFF
    changed_header = dict(header, nonce=changed_nonce)
    changed_hash = displayed_hash(block_header(changed_header))
    if changed_hash == calculated:
        raise ValueError("Changed nonce did not change the header hash.")

    outputs = [
        sum(satoshis(item["value"]) for item in transaction["vout"])
        for transaction in block["tx"]
    ]
    txids = [transaction["txid"] for transaction in block["tx"]]
    if lab["txid"] not in txids:
        raise ValueError("The recorded payment is missing from the recorded block.")

    print(json_text({
        "height": block["height"],
        "transaction_count": len(txids),
        "txids": txids,
        "transaction_output_sats": outputs,
        "all_output_sats": sum(outputs),
        "block_weight": block["weight"],
        "header_fields": {
            name: header[name]
            for name in ("version", "previousblockhash", "merkleroot", "time", "bits", "nonce")
        },
        "header_length": len(raw),
        "header_hex": raw.hex(),
        "rpc_header_hex": raw_from_node,
        "rpc_hash": blockhash,
        "calculated_hash": calculated,
        "changed_nonce_hash": changed_hash,
    }))


if __name__ == "__main__":
    run_command(main)
