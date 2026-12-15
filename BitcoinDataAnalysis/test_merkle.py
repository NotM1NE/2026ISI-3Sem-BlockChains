"""Compare the Libbitcoin executable with independent hashlib results and real vectors."""

import argparse
from hashlib import sha256
from pathlib import Path
import subprocess
import tempfile



ROOT = Path(__file__).parent
HISTORICAL_ROOT = "f3e94742aca4b5ef85488dc37c06c3282295ffec960994b2c0d5ac2a25a95766"
REGTEST_ROOT = "34e0595830e8b1dcebe50154ad56c3c0205b390f4f4503657c6c2a10811ce3b1"


def hash256(data):
    return sha256(sha256(data).digest()).digest()


def reference_root(txids):
    level = [bytes.fromhex(txid)[::-1] for txid in txids]
    while len(level) > 1:
        if len(level) % 2:
            level.append(level[-1])
        level = [hash256(level[index] + level[index + 1]) for index in range(0, len(level), 2)]
    return level[0][::-1].hex()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("executable", type=Path)
    args = parser.parse_args()
    command = [str(args.executable.resolve())]
    historical = (ROOT / "fixtures" / "block100000-txids.txt").read_text(encoding="ascii").splitlines()
    extra = "fd" * 32
    regtest = (ROOT / "evidence" / "regtest-txids.txt").read_text(encoding="ascii").splitlines()

    with tempfile.TemporaryDirectory() as directory:
        path = Path(directory) / "txids.txt"

        def run_case(txids, expected):
            path.write_text("".join(f"{txid}\n" for txid in txids), encoding="ascii")
            result = subprocess.run(
                [*command, str(path)], capture_output=True, text=True, timeout=15, check=False,
            )
            if expected is None:
                if result.returncode == 0:
                    raise AssertionError(f"Invalid leaf list was accepted: {txids}")
            else:
                lines = result.stdout.strip().splitlines()
                last_line = lines[-1] if lines else ""
                actual = last_line.removeprefix("Markle hash: ").strip()

                if result.returncode != 0 or actual != expected:
                    raise AssertionError(f"Unexpected result: {result.stdout} {result.stderr}")

        for count in (1, 2, 3, 5):
            txids = (historical + [extra])[:count]
            run_case(txids, reference_root(txids))

        run_case(historical, HISTORICAL_ROOT)
        changed = [extra, *historical[1:]]
        reordered = [historical[1], historical[0], *historical[2:]]
        for txids in (changed, reordered):
            expected = reference_root(txids)
            if expected == HISTORICAL_ROOT:
                raise AssertionError("Changed input unexpectedly kept the historical root.")
            run_case(txids, expected)

        for invalid in ([], ["ff"], ["g0" * 32]):
            run_case(invalid, None)

        run_case(regtest, REGTEST_ROOT)
        print("11 Merkle checks passed (historical, regtest, edge and altered inputs).")


if __name__ == "__main__":
    main()
