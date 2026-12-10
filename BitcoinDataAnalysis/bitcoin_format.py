"""Byte-level Bitcoin serialization checks used by the RPC analyses."""

from hashlib import sha256
import struct


def hash256(data):
    return sha256(sha256(data).digest()).digest()


def displayed_hash(data):
    return hash256(data)[::-1].hex()


def hash_bytes(value):
    if len(value) != 64:
        raise ValueError("A Bitcoin hash must contain exactly 64 hexadecimal characters.")
    decoded = bytes.fromhex(value)
    if len(decoded) != 32:
        raise ValueError("A Bitcoin hash must decode to 32 bytes.")
    return decoded[::-1]


def block_header(header):
    return (
        struct.pack("<I", header["version"] & 0xFFFFFFFF)
        + hash_bytes(header["previousblockhash"])
        + hash_bytes(header["merkleroot"])
        + struct.pack("<III", header["time"], int(header["bits"], 16), header["nonce"])
    )


class ByteReader:
    def __init__(self, data):
        self.data = data
        self.position = 0

    def read(self, length):
        end = self.position + length
        if end > len(self.data):
            raise ValueError("Transaction bytes ended unexpectedly.")
        value = self.data[self.position:end]
        self.position = end
        return value

    def compact_size(self):
        prefix = self.read(1)[0]
        if prefix < 253:
            return prefix
        size = {253: 2, 254: 4, 255: 8}[prefix]
        return int.from_bytes(self.read(size), "little")

    def skip_script(self):
        self.read(self.compact_size())


def serialize_without_witness(raw):
    reader = ByteReader(raw)
    version = reader.read(4)
    has_witness = raw[4:6] == b"\x00\x01"
    if has_witness:
        reader.read(2)

    body_start = reader.position
    inputs = reader.compact_size()
    for _ in range(inputs):
        reader.read(36)
        reader.skip_script()
        reader.read(4)

    outputs = reader.compact_size()
    for _ in range(outputs):
        reader.read(8)
        reader.skip_script()
    body = raw[body_start:reader.position]

    if has_witness:
        for _ in range(inputs):
            for _ in range(reader.compact_size()):
                reader.skip_script()

    locktime = reader.read(4)
    if reader.position != len(raw):
        raise ValueError("Unexpected trailing transaction bytes.")

    return version + body + locktime


def transaction_metrics(transaction, raw_hex):
    raw = bytes.fromhex(raw_hex)
    base = serialize_without_witness(raw)
    weight = 3 * len(base) + len(raw)
    vsize = (weight + 3) // 4
    expected = {
        "txid": displayed_hash(base),
        "hash": displayed_hash(raw),
        "size": len(raw),
        "weight": weight,
        "vsize": vsize,
    }

    for field, value in expected.items():
        if transaction[field] != value:
            raise ValueError(f"{field} differs from independently calculated value.")

    return {
        **expected,
        "base_size": len(base),
        "input_scripts": [
            {
                "scriptSig": entry.get("scriptSig", {}).get("hex"),
                "txinwitness": entry.get("txinwitness", []),
            }
            for entry in transaction["vin"]
        ],
    }
