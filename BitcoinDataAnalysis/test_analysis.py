"""Offline checks for the byte-format and RPC result evidence."""

from pathlib import Path
import unittest

from bitcoin_format import block_header, displayed_hash, hash_bytes, serialize_without_witness
from rpc_client import load_json, satoshis
from rpc_transaction import funding_inputs, payment_outputs


ROOT = Path(__file__).parent
EVIDENCE = ROOT / "evidence"
FIXTURES = ROOT / "fixtures"


class BitcoinAnalysisTests(unittest.TestCase):
    def test_exact_satoshi_conversion(self):
        self.assertEqual(satoshis("0.00000001"), 1)
        with self.assertRaises(ValueError):
            satoshis("0.000000001")

    def test_mainnet_header_fixture(self):
        raw = bytes.fromhex((FIXTURES / "block100000.header").read_text(encoding="ascii"))
        expected = (FIXTURES / "block100000.hash").read_text(encoding="ascii").strip()
        rpc = load_json(FIXTURES / "block100000-rpc.json")
        self.assertEqual(len(raw), 80)
        self.assertEqual(block_header(rpc["header"]), raw)
        self.assertEqual(rpc["raw_header"], raw.hex())
        self.assertEqual(rpc["blockhash"], expected)
        self.assertEqual(displayed_hash(raw), expected)

    def test_regtest_header_matches_node_and_nonce_changes_hash(self):
        result = load_json(EVIDENCE / "rpc_block.json")
        raw = block_header(result["header_fields"])
        self.assertEqual(raw.hex(), result["rpc_header_hex"])
        self.assertEqual(displayed_hash(raw), result["rpc_hash"])
        changed = dict(result["header_fields"], nonce=42)
        if changed["nonce"] == result["header_fields"]["nonce"]:
            changed["nonce"] += 1
        self.assertNotEqual(displayed_hash(block_header(changed)), result["rpc_hash"])

    def test_segwit_stripping_and_legacy_serialization(self):
        lab = load_json(EVIDENCE / "lab.json")
        result = load_json(EVIDENCE / "rpc_transaction.json")
        raw = bytes.fromhex(lab["raw_payment"])
        base = serialize_without_witness(raw)
        self.assertEqual(displayed_hash(base), result["segwit"]["txid"])
        self.assertEqual(displayed_hash(raw), result["segwit"]["hash"])
        self.assertEqual(3 * len(base) + len(raw), result["segwit"]["weight"])

        legacy = bytes.fromhex((FIXTURES / "legacy.hex").read_text(encoding="ascii"))
        self.assertEqual(serialize_without_witness(legacy), legacy)
        self.assertEqual(displayed_hash(legacy), result["legacy"]["txid"])

    def test_unknown_prevout_and_output_without_address(self):
        with self.assertRaisesRegex(ValueError, "Missing previous output"):
            funding_inputs({"vin": [{"txid": "sample", "vout": 1}]}, [
                {"txid": "sample", "vout": 0, "amount": "5"},
            ])

        transaction = {"vout": [
            {"n": 0, "value": "0", "scriptPubKey": {"type": "nulldata"}},
            {"n": 1, "value": "1", "scriptPubKey": {"type": "witness_v0_keyhash", "address": "recipient"}},
        ]}
        outputs = payment_outputs(transaction, "recipient")
        self.assertIsNone(outputs[0]["address"])
        self.assertEqual(outputs[1]["role"], "recipient")

    def test_invalid_hex_length_and_truncated_transaction(self):
        with self.assertRaises(ValueError):
            hash_bytes("ab")
        with self.assertRaises(ValueError):
            serialize_without_witness(b"\x00")


if __name__ == "__main__":
    unittest.main()
