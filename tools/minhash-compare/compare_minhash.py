"""Prints Python MinHash-128 similarity scores for labelled schema pairs.

Reads docs/research/dataset/labelled-pairs.json, tokenizes each schema with
tokenize_schema_syntactic from docs/research/fingerprint-candidates/
prototype_fingerprinters.py, and prints one score per pair with two decimals.

Run from the repository root:
    py -3 tools/minhash-compare/compare_minhash.py
"""

import json
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
PROTOTYPE_DIR = REPO_ROOT / "docs" / "research" / "fingerprint-candidates"
PAIRS_PATH = REPO_ROOT / "docs" / "research" / "dataset" / "labelled-pairs.json"
SCHEMA_DIR = REPO_ROOT / "docs" / "research" / "dataset" / "schemas"

sys.path.insert(0, str(PROTOTYPE_DIR))
from prototype_fingerprinters import MinHashFingerprinter, tokenize_schema_syntactic

PAIR_IDS = [
    "CASE-01",
    "CASE-02",
    "CASE-04",
    "CASE-05",
    "CASE-08",
    "CASE-09",
    "CASE-10",
    "CASE-11",
]


def main() -> None:
    with PAIRS_PATH.open(encoding="utf-8") as f:
        pairs = {p["id"]: p for p in json.load(f)["pairs"]}

    fingerprinter = MinHashFingerprinter(num_perm=128)

    print(f"{'Pair':<8} | {'Expected':<14} | {'Python MinHash-128'}")
    print("-" * 42)
    for pair_id in PAIR_IDS:
        pair = pairs[pair_id]
        token_sets = []
        for file_name in (pair["schema_a"], pair["schema_b"]):
            with (SCHEMA_DIR / file_name).open(encoding="utf-8") as f:
                token_sets.append(tokenize_schema_syntactic(json.load(f)))
        score = fingerprinter.compare(
            fingerprinter.generate(token_sets[0]),
            fingerprinter.generate(token_sets[1]),
        )
        print(f"{pair_id:<8} | {pair['expected_relationship']:<14} | {score:.2f}")


if __name__ == "__main__":
    main()
