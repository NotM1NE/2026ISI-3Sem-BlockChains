"""Interpret a regtest payment, calculate its fee and compare legacy with SegWit."""

from decimal import Decimal
from pathlib import Path

from bitcoin_format import transaction_metrics
from rpc_client import command_parser, connect, json_text, load_json, run_command, satoshis


def funding_inputs(transaction, prevouts):
    by_outpoint = {(item["txid"], item["vout"]): item for item in prevouts}
    inputs = []

    for entry in transaction["vin"]:
        if "coinbase" in entry:
            raise ValueError("The fee formula applies to regular payments, not coinbase.")
        outpoint = (entry["txid"], entry["vout"])
        if outpoint not in by_outpoint:
            raise ValueError(f"Missing previous output {outpoint[0]}:{outpoint[1]}.")

        inputs.append({"txid": outpoint[0], "vout": outpoint[1], "sats": satoshis(by_outpoint[outpoint]["amount"])})

    return inputs


def payment_outputs(transaction, recipient):
    outputs = []
    for entry in transaction["vout"]:
        script = entry["scriptPubKey"]
        address = script.get("address")
        if address == recipient:
            role = "recipient"
        elif address:
            role = "change in this single-recipient payment"
        else:
            role = "output without a single address"

        outputs.append({
            "vout": entry["n"],
            "sats": satoshis(entry["value"]),
            "script_type": script["type"],
            "address": address,
            "role": role,
        })

    if sum(item["sats"] for item in outputs if item["role"] == "recipient") != 100_000_000:
        raise ValueError("Recipient outputs do not sum to the expected 1 BTC.")

    return outputs


def main():
    parser = command_parser(__doc__)
    parser.add_argument("--evidence", default="evidence", type=Path)
    parser.add_argument("--legacy", default=Path(__file__).parent / "fixtures" / "legacy.hex", type=Path)
    args = parser.parse_args()
    rpc = connect(args)
    lab = load_json(args.evidence / "lab.json")
    prevouts = load_json(args.evidence / "prevouts.json")

    payment = rpc.call("getrawtransaction", lab["txid"], 1, lab["blockhash"])
    legacy_hex = args.legacy.read_text(encoding="ascii").strip()
    legacy = rpc.call("decoderawtransaction", legacy_hex)
    inputs = funding_inputs(payment, prevouts)
    outputs = payment_outputs(payment, lab["recipient"])

    input_total = sum(item["sats"] for item in inputs)
    output_total = sum(item["sats"] for item in outputs)
    fee = input_total - output_total
    wallet = rpc.call("gettransaction", lab["txid"], wallet="MIF")
    wallet_fee = satoshis(wallet["fee"])
    if fee < 0 or wallet_fee != -fee:
        raise ValueError(f"Calculated fee {fee} sats disagrees with MIF wallet fee {wallet_fee} sats.")

    print(json_text({
        "inputs": inputs,
        "outputs": outputs,
        "input_sats": input_total,
        "output_sats": output_total,
        "fee_sats": fee,
        "wallet_fee_sats": wallet_fee,
        "fee_rate_sat_per_vb": Decimal(fee) / payment["vsize"],
        "segwit": transaction_metrics(payment, payment["hex"]),
        "legacy": transaction_metrics(legacy, legacy_hex),
    }))


if __name__ == "__main__":
    run_command(main)
