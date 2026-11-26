#!/usr/bin/env python3
"""
Phase 3 Compact Fingerprinting Benchmark (Fixed Seed, Reproducible)
Tests:
  1. Length vs. Accuracy (100, 80, 64, 48 chars) against Exact Jaccard
  2. Juan's 3 Rules: <= 100 chars, 100% ONLY on exact equality, >90% & <100% on minimum:0 vs minimum:18
  3. Whole-schema vs. Per-node hashing on Blaze canonical outputs
"""

import base64
import hashlib
import json
import math
import subprocess
import sys
from pathlib import Path

SEED = 42
REPO_ROOT = Path(__file__).resolve().parents[3]
DATASET_DIR = REPO_ROOT / "docs" / "research" / "dataset"
BLAZE_DIR = REPO_ROOT / "docs" / "research" / "blaze-canonicalization"


# ---------------------------------------------------------------------------
# 1. Tokenization & Canonical Exact Hash
# ---------------------------------------------------------------------------
def canonical_json_bytes(obj) -> bytes:
    return json.dumps(obj, sort_keys=True, separators=(",", ":")).encode("utf-8")


def exact_hash_prefix(obj, num_bytes: int = 8) -> str:
    """8 bytes = 64 bits -> 11 Base64URL chars (no padding)."""
    digest = hashlib.sha256(canonical_json_bytes(obj)).digest()[:num_bytes]
    return base64.urlsafe_b64encode(digest).decode("ascii").rstrip("=")


def extract_tokens(obj, path="$") -> set[str]:
    """
    Structural tokenizer covering properties, types, required, constraint values,
    items, definitions/$defs, allOf/anyOf/oneOf, additionalProperties, and $ref.
    """
    tokens = set()
    if isinstance(obj, dict):
        for k, v in obj.items():
            # Ignore metadata/draft URI for structural similarity (exact hash still catches it)
            if k in ("$schema", "$id", "title", "description", "$comment"):
                continue
            key_path = f"{path}.{k}"
            if k == "required" and isinstance(v, list):
                for req in v:
                    tokens.add(f"{path}.required:{req}")
            elif k in ("properties", "definitions", "$defs") and isinstance(v, dict):
                for prop_name, prop_val in v.items():
                    tokens.add(f"{key_path}:{prop_name}")
                    tokens.update(extract_tokens(prop_val, f"{key_path}.{prop_name}"))
            elif k in ("allOf", "anyOf", "oneOf") and isinstance(v, list):
                tokens.add(f"{key_path}:count={len(v)}")
                for idx, sub in enumerate(v):
                    tokens.update(extract_tokens(sub, f"{key_path}[{idx}]"))
            elif isinstance(v, (dict, list)):
                tokens.add(f"{key_path}:present")
                tokens.update(extract_tokens(v, key_path))
            else:
                # Include both presence AND value so minimum:0 vs minimum:18 differs slightly
                tokens.add(f"{key_path}:present")
                tokens.add(f"{key_path}={v}")
    elif isinstance(obj, list):
        for idx, item in enumerate(obj):
            if isinstance(item, (dict, list)):
                tokens.update(extract_tokens(item, f"{path}[{idx}]"))
            else:
                tokens.add(f"{path}[]={item}")
    return tokens


def exact_jaccard(a: set[str], b: set[str]) -> float:
    if not a and not b:
        return 1.0
    union = len(a | b)
    return len(a & b) / union if union else 0.0


# ---------------------------------------------------------------------------
# 2. Hashing Helpers (Deterministic, Fixed Seed)
# ---------------------------------------------------------------------------
def hash64(token: str, salt: int) -> int:
    h = hashlib.blake2b(
        f"{SEED}:{salt}:{token}".encode("utf-8"), digest_size=8
    ).digest()
    return int.from_bytes(h, "little")


def pack_bits_b64(bits: list[int]) -> str:
    byte_arr = bytearray((len(bits) + 7) // 8)
    for i, bit in enumerate(bits):
        if bit:
            byte_arr[i // 8] |= 1 << (i % 8)
    return base64.urlsafe_b64encode(bytes(byte_arr)).decode("ascii").rstrip("=")


def unpack_bits_b64(s: str, num_bits: int) -> list[int]:
    pad = "=" * ((4 - len(s) % 4) % 4)
    raw = base64.urlsafe_b64decode(s + pad)
    return [(raw[i // 8] >> (i % 8)) & 1 for i in range(num_bits)]


# ---------------------------------------------------------------------------
# 3. Compact Fingerprinting Algorithms (Format: <11-char exact>:<sig>)
# ---------------------------------------------------------------------------
def split_fp(fp: str) -> tuple[str, str]:
    exact, sig = fp.split(":", 1)
    return exact, sig


def cap_non_exact(sim: float) -> float:
    """Enforce Juan's rule: 100% ONLY when exact hashes match."""
    return min(max(sim, 0.0), 0.999)


# --- A. Standard 32-bit MinHash (Baseline) ---
def fp_minhash32(obj, tokens: set[str], max_chars: int = 100) -> str:
    ex = exact_hash_prefix(obj)
    sig_chars = max_chars - len(ex) - 1
    num_bytes = (sig_chars * 6) // 8
    k = num_bytes // 4  # 4 bytes (32 bits) per permutation
    mins = []
    for i in range(k):
        m = min((hash64(t, i) & 0xFFFFFFFF for t in tokens), default=0)
        mins.append(m.to_bytes(4, "little"))
    sig = base64.urlsafe_b64encode(b"".join(mins)).decode("ascii").rstrip("=")
    fp = f"{ex}:{sig}"
    assert len(fp) <= max_chars, f"Length {len(fp)} > {max_chars}"
    return fp


def sim_minhash32(fp_a: str, fp_b: str) -> float:
    ex_a, sig_a = split_fp(fp_a)
    ex_b, sig_b = split_fp(fp_b)
    if ex_a == ex_b:
        return 1.0
    raw_a = base64.urlsafe_b64decode(sig_a + "=" * ((4 - len(sig_a) % 4) % 4))
    raw_b = base64.urlsafe_b64decode(sig_b + "=" * ((4 - len(sig_b) % 4) % 4))
    k = min(len(raw_a), len(raw_b)) // 4
    matches = sum(
        1 for i in range(k) if raw_a[4 * i : 4 * i + 4] == raw_b[4 * i : 4 * i + 4]
    )
    return cap_non_exact(matches / k if k else 0.0)


# --- B. b-bit MinHash (b = 1, 2, 4, 8) ---
def fp_bbit_minhash(obj, tokens: set[str], b: int = 4, max_chars: int = 100) -> str:
    ex = exact_hash_prefix(obj)
    sig_chars = max_chars - len(ex) - 1
    total_bits = ((sig_chars * 6) // 8) * 8
    k = total_bits // b
    mask = (1 << b) - 1
    bits = []
    for i in range(k):
        m = min((hash64(t, i) for t in tokens), default=0) & mask
        for bit_idx in range(b):
            bits.append((m >> bit_idx) & 1)
    sig = pack_bits_b64(bits)
    fp = f"{ex}:{sig}"
    assert len(fp) <= max_chars, f"Length {len(fp)} > {max_chars}"
    return fp


def sim_bbit_minhash(fp_a: str, fp_b: str, b: int = 4, max_chars: int = 100) -> float:
    ex_a, sig_a = split_fp(fp_a)
    ex_b, sig_b = split_fp(fp_b)
    if ex_a == ex_b:
        return 1.0
    sig_chars = max_chars - len(ex_a) - 1
    total_bits = ((sig_chars * 6) // 8) * 8
    k = total_bits // b
    bits_a = unpack_bits_b64(sig_a, k * b)
    bits_b = unpack_bits_b64(sig_b, k * b)
    matches = sum(
        1
        for i in range(k)
        if bits_a[i * b : (i + 1) * b] == bits_b[i * b : (i + 1) * b]
    )
    p_match = matches / k if k else 0.0
    # Unbiased b-bit MinHash estimator
    est = (p_match - (2**-b)) / (1.0 - (2**-b))
    return cap_non_exact(est)


# --- C. Densified One-Permutation Hashing (OPH) + b-bit ---
def fp_oph_bbit(obj, tokens: set[str], b: int = 4, max_chars: int = 100) -> str:
    ex = exact_hash_prefix(obj)
    sig_chars = max_chars - len(ex) - 1
    total_bits = ((sig_chars * 6) // 8) * 8
    k = total_bits // b
    buckets: list[int | None] = [None] * k
    for t in tokens:
        h = hash64(t, 99991)
        idx = h % k
        val = h // k
        if buckets[idx] is None or val < buckets[idx]:
            buckets[idx] = val
    # Optimal densification (fallback to next non-empty bucket)
    if any(v is not None for v in buckets):
        for i in range(k):
            if buckets[i] is None:
                step = 1
                while buckets[(i + step) % k] is None:
                    step += 1
                buckets[i] = buckets[(i + step) % k]
    else:
        buckets = [0] * k
    mask = (1 << b) - 1
    bits = []
    for v in buckets:
        m = (v or 0) & mask
        for bit_idx in range(b):
            bits.append((m >> bit_idx) & 1)
    sig = pack_bits_b64(bits)
    fp = f"{ex}:{sig}"
    assert len(fp) <= max_chars, f"Length {len(fp)} > {max_chars}"
    return fp


# --- D. SimHash ---
def fp_simhash(obj, tokens: set[str], max_chars: int = 100) -> str:
    ex = exact_hash_prefix(obj)
    sig_chars = max_chars - len(ex) - 1
    num_bits = ((sig_chars * 6) // 8) * 8
    weights = [0] * num_bits
    for t in tokens:
        # Generate deterministic bitstream for token
        chunks = (num_bits + 63) // 64
        bit_pos = 0
        for c in range(chunks):
            h = hash64(t, 7000 + c)
            for j in range(64):
                if bit_pos >= num_bits:
                    break
                weights[bit_pos] += 1 if ((h >> j) & 1) else -1
                bit_pos += 1
    bits = [1 if w >= 0 else 0 for w in weights]
    sig = pack_bits_b64(bits)
    fp = f"{ex}:{sig}"
    assert len(fp) <= max_chars, f"Length {len(fp)} > {max_chars}"
    return fp


def sim_simhash(fp_a: str, fp_b: str, max_chars: int = 100) -> float:
    ex_a, sig_a = split_fp(fp_a)
    ex_b, sig_b = split_fp(fp_b)
    if ex_a == ex_b:
        return 1.0
    sig_chars = max_chars - len(ex_a) - 1
    num_bits = ((sig_chars * 6) // 8) * 8
    bits_a = unpack_bits_b64(sig_a, num_bits)
    bits_b = unpack_bits_b64(sig_b, num_bits)
    hamming = sum(1 for a, b in zip(bits_a, bits_b) if a != b)
    # Cosine-like angular similarity from SimHash Hamming distance
    sim = 1.0 - (hamming / num_bits)
    return cap_non_exact(sim)


# ---------------------------------------------------------------------------
# 4. Run Experiments
# ---------------------------------------------------------------------------
def get_git_commit() -> str:
    try:
        return subprocess.check_output(
            ["git", "rev-parse", "--short", "HEAD"], cwd=REPO_ROOT, text=True
        ).strip()
    except Exception:
        return "unknown"


def get_blaze_commit() -> str:
    p = BLAZE_DIR / "BLAZE_COMMIT.txt"
    return p.read_text(encoding="utf-8").strip() if p.exists() else "unknown"


def main():
    print("=" * 72)
    print("PHASE 3 COMPACT FINGERPRINTING BENCHMARK")
    print(f"Repo Commit : {get_git_commit()}")
    print(f"Blaze Commit: {get_blaze_commit()}")
    print(f"Seed        : {SEED}")
    print(f"Command     : python {' '.join(sys.argv)}")
    print("=" * 72)

    # Load labelled pairs
    pairs_file = DATASET_DIR / "labelled-pairs.json"
    pairs_data = json.loads(pairs_file.read_text(encoding="utf-8"))
    pairs = pairs_data if isinstance(pairs_data, list) else pairs_data.get("pairs", [])

    schemas = {}
    for p in (DATASET_DIR / "schemas").glob("*.json"):
        if p.stat().st_size > 0:
            schemas[p.name] = json.loads(p.read_text(encoding="utf-8"))

    # Add Juan's explicit minimum:0 vs minimum:18 test schemas
    min0 = {
        "type": "object",
        "properties": {
            "name": {"type": "string"},
            "age": {"type": "integer", "minimum": 0},
        },
        "required": ["name"],
    }
    min18 = {
        "type": "object",
        "properties": {
            "name": {"type": "string"},
            "age": {"type": "integer", "minimum": 18},
        },
        "required": ["name"],
    }

    algos = [
        (
            "MinHash-32bit",
            lambda o, t, L: fp_minhash32(o, t, L),
            lambda a, b, L: sim_minhash32(a, b),
        ),
        (
            "bBit-MinHash(b=1)",
            lambda o, t, L: fp_bbit_minhash(o, t, 1, L),
            lambda a, b, L: sim_bbit_minhash(a, b, 1, L),
        ),
        (
            "bBit-MinHash(b=2)",
            lambda o, t, L: fp_bbit_minhash(o, t, 2, L),
            lambda a, b, L: sim_bbit_minhash(a, b, 2, L),
        ),
        (
            "bBit-MinHash(b=4)",
            lambda o, t, L: fp_bbit_minhash(o, t, 4, L),
            lambda a, b, L: sim_bbit_minhash(a, b, 4, L),
        ),
        (
            "bBit-MinHash(b=8)",
            lambda o, t, L: fp_bbit_minhash(o, t, 8, L),
            lambda a, b, L: sim_bbit_minhash(a, b, 8, L),
        ),
        (
            "OPH-bBit(b=4)",
            lambda o, t, L: fp_oph_bbit(o, t, 4, L),
            lambda a, b, L: sim_bbit_minhash(a, b, 4, L),
        ),
        (
            "SimHash",
            lambda o, t, L: fp_simhash(o, t, L),
            lambda a, b, L: sim_simhash(a, b, L),
        ),
    ]

    # --- EXPERIMENT 1: Length vs. Accuracy (MAE against Exact Jaccard) ---
    print("\n[EXPERIMENT 1] Length vs. MAE (Mean Absolute Error vs. Exact Jaccard)")
    lengths = [100, 80, 64, 48]
    header = (
        f"{'Algorithm':<20} | "
        + " | ".join(f"L={L:<3} MAE" for L in lengths)
        + " | min0 vs min18 (L=100)"
    )
    print(header)
    print("-" * len(header))

    t_min0, t_min18 = extract_tokens(min0), extract_tokens(min18)
    j_min = exact_jaccard(t_min0, t_min18)

    for name, fp_fn, sim_fn in algos:
        maes = []
        for L in lengths:
            errs = []
            for pair in pairs:
                a_name = pair.get("schemaA") or pair.get("schema_a") or pair.get("a")
                b_name = pair.get("schemaB") or pair.get("schema_b") or pair.get("b")
                if a_name not in schemas or b_name not in schemas:
                    continue
                sa, sb = schemas[a_name], schemas[b_name]
                ta, tb = extract_tokens(sa), extract_tokens(sb)
                true_j = exact_jaccard(ta, tb)
                est = sim_fn(fp_fn(sa, ta, L), fp_fn(sb, tb, L), L)
                errs.append(abs(true_j - est))
            maes.append(sum(errs) / len(errs) if errs else 0.0)
        s_min = sim_fn(fp_fn(min0, t_min0, 100), fp_fn(min18, t_min18, 100), 100)
        row = (
            f"{name:<20} | "
            + " | ".join(f"{m:8.4f}" for m in maes)
            + f" | {s_min*100:6.2f}% (Jaccard={j_min*100:.2f}%)"
        )
        print(row)

    # --- EXPERIMENT 2: Whole-Schema vs. Per-Node on Blaze Canonical Outputs ---
    sys.path.insert(0, str(BLAZE_DIR))
    from serialize_nodes import serialize_file

    def node_tokens(node_str: str) -> set[str]:
        """Split a serialized Blaze node string into structural clauses + 4-char shingles."""
        toks = set()
        for part in (
            node_str.replace("{", ";")
            .replace("}", ";")
            .replace("[", ";")
            .replace("]", ";")
            .split(";")
        ):
            part = part.strip()
            if part:
                toks.add(part)
        # Add 5-char shingles for fine-grained sensitivity on small nodes
        for i in range(max(0, len(node_str) - 4)):
            toks.add(f"sh:{node_str[i:i+5]}")
        return toks

    print(
        "\n[EXPERIMENT 2] Blaze Canonical Outputs: Whole-Schema vs. Per-Node (L=100, bBit-MinHash b=4)"
    )
    canon_dir = BLAZE_DIR / "schemas"
    test_pairs = [
        (
            "01-basic.canonical.json",
            "02-reordered.canonical.json",
            "Identical after canonicalization",
        ),
        ("01-basic.canonical.json", "03-renamed.canonical.json", "Property renamed"),
        (
            "01-basic.canonical.json",
            "17-min-changed.canonical.json",
            "Small constraint change",
        ),
        ("01-basic.canonical.json", "18-prop-added.canonical.json", "Property added"),
        (
            "01-basic.canonical.json",
            "19-prop-removed.canonical.json",
            "Property removed",
        ),
        ("05-with-ref.canonical.json", "06-inline.canonical.json", "$ref vs inline"),
        (
            "16a-integer.canonical.json",
            "16b-number.canonical.json",
            "integer vs number",
        ),
        ("01-basic.canonical.json", "09-unrelated.canonical.json", "Unrelated"),
    ]
    print(
        f"{'Pair':<48} | {'Whole-Schema':<12} | {'Per-Node Avg':<12} | {'Nodes(A/B)':<10} | Note"
    )
    print("-" * 118)
    for fa, fb, note in test_pairs:
        pa, pb = canon_dir / fa, canon_dir / fb
        if not pa.exists() or not pb.exists():
            continue
        sa = serialize_file(str(pa))
        sb = serialize_file(str(pb))

        # 1. Whole-Schema: fingerprint the serialized root string
        wa = fp_bbit_minhash(sa["root"], node_tokens(sa["root"]), b=4, max_chars=100)
        wb = fp_bbit_minhash(sb["root"], node_tokens(sb["root"]), b=4, max_chars=100)
        whole_sim = sim_bbit_minhash(wa, wb, b=4, max_chars=100)

        # 2. Per-Node: fingerprint each serialized node, then symmetric best-match average
        fps_a = [
            fp_bbit_minhash(n, node_tokens(n), b=4, max_chars=100) for n in sa["nodes"]
        ]
        fps_b = [
            fp_bbit_minhash(n, node_tokens(n), b=4, max_chars=100) for n in sb["nodes"]
        ]
        if sa["root"] == sb["root"]:
            node_sim = 1.0
        elif fps_a and fps_b:
            score_ab = sum(
                max(sim_bbit_minhash(a, b, 4, 100) for b in fps_b) for a in fps_a
            ) / len(fps_a)
            score_ba = sum(
                max(sim_bbit_minhash(b, a, 4, 100) for a in fps_a) for b in fps_b
            ) / len(fps_b)
            node_sim = cap_non_exact((score_ab + score_ba) / 2.0)
        else:
            node_sim = 0.0

        nodes_col = f"{len(fps_a)}/{len(fps_b)}"
        print(
            f"{fa[:22]} vs {fb[:22]:<22} | {whole_sim*100:10.2f}% | {node_sim*100:10.2f}% | {nodes_col:<10} | {note}"
        )


if __name__ == "__main__":
    main()
