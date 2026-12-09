#!/usr/bin/env python3
"""
Phase 3 Compact Fingerprinting Benchmark (Fixed Seed, Reproducible)

Implements the canonical compact-bbit-minhash-v1 specification (SHA-256 based,
<= 100 ASCII characters) and runs:
  1. Length vs. Accuracy (L = 100, 80, 64, 48) against Exact Jaccard on raw schemas
  2. Whole-Schema vs. Per-Node on Blaze Canonical Format v1.0 outputs
  3. Constraint Sensitivity Study (minimum, maximum, minLength, maxLength, enum)

Includes an automated sanity guard that exits non-zero if all pairs in an
experiment collapse to identical fingerprints or identical scores.
"""

from __future__ import annotations

import argparse
import base64
import hashlib
import json
import math
import struct
import subprocess
import sys
from pathlib import Path
from typing import Any

SEED = 42
ALGO_VERSION = "compact-bbit-minhash-v1"
EXACT_BYTES = 8  # 64 bits -> 11 Base64URL chars (unpadded)
MAX_CHARS = 100

REPO_ROOT = Path(__file__).resolve().parents[3]
DATASET_DIR = REPO_ROOT / "docs" / "research" / "dataset"
BLAZE_DIR = REPO_ROOT / "docs" / "research" / "blaze-canonicalization"

SKIP_METADATA_KEYS = frozenset(
    {"$schema", "$id", "id", "title", "description", "$comment", "examples", "default"}
)
NUMERIC_CONSTRAINT_KEYS = frozenset(
    {
        "minimum",
        "maximum",
        "exclusiveMinimum",
        "exclusiveMaximum",
        "minLength",
        "maxLength",
        "minItems",
        "maxItems",
        "minProperties",
        "maxProperties",
        "multipleOf",
        "divisibleBy",
    }
)


# ---------------------------------------------------------------------------
# 1. Cross-Language Canonical JSON Serialization & Scalar Formatting
# ---------------------------------------------------------------------------
def canon_number(value: int | float) -> str:
    """Format JSON numbers identically across Python and .NET 10."""
    if isinstance(value, float):
        if math.isnan(value) or math.isinf(value):
            raise ValueError(f"Non-finite float not valid in JSON: {value}")
        if value == 0.0:
            return "0"
        if value.is_integer() and abs(value) < 9_007_199_254_740_992:  # 2^53
            return str(int(value))
        # Python 3.14 repr/str uses shortest round-trip IEEE 754 representation
        return repr(value)
    return str(value)


def canon_string_literal(s: str) -> str:
    """Minimal JSON string escaping leaving valid UTF-8 characters unescaped."""
    out = ['"']
    for ch in s:
        code = ord(ch)
        if ch == '"':
            out.append('\\"')
        elif ch == "\\":
            out.append("\\\\")
        elif ch == "\b":
            out.append("\\b")
        elif ch == "\f":
            out.append("\\f")
        elif ch == "\n":
            out.append("\\n")
        elif ch == "\r":
            out.append("\\r")
        elif ch == "\t":
            out.append("\\t")
        elif code < 0x20:
            out.append(f"\\u{code:04x}")
        else:
            out.append(ch)
    out.append('"')
    return "".join(out)


def canonical_json_str(obj: Any) -> str:
    """Deterministic key-sorted, no-whitespace, raw-UTF-8 JSON serialization."""
    if obj is None:
        return "null"
    if isinstance(obj, bool):
        return "true" if obj else "false"
    if isinstance(obj, (int, float)):
        return canon_number(obj)
    if isinstance(obj, str):
        return canon_string_literal(obj)
    if isinstance(obj, list):
        return "[" + ",".join(canonical_json_str(item) for item in obj) + "]"
    if isinstance(obj, dict):
        items = sorted(obj.items(), key=lambda kv: kv[0])
        return (
            "{"
            + ",".join(
                f"{canon_string_literal(str(k))}:{canonical_json_str(v)}"
                for k, v in items
            )
            + "}"
        )
    raise TypeError(f"Unsupported type for canonical JSON: {type(obj).__name__}")


def canonical_json_bytes(obj: Any) -> bytes:
    return canonical_json_str(obj).encode("utf-8")


def canon_scalar(value: Any) -> str:
    """Canonical string representation for scalar token values."""
    if value is None:
        return "null"
    if isinstance(value, bool):
        return "true" if value else "false"
    if isinstance(value, (int, float)):
        return canon_number(value)
    if isinstance(value, str):
        return value
    return canonical_json_str(value)


def exact_hash_prefix(obj: Any, num_bytes: int = EXACT_BYTES) -> str:
    """First 8 bytes (64 bits) of SHA-256(canonical_json_bytes) -> 11 Base64URL chars."""
    digest = hashlib.sha256(canonical_json_bytes(obj)).digest()[:num_bytes]
    return base64.urlsafe_b64encode(digest).decode("ascii").rstrip("=")


# ---------------------------------------------------------------------------
# 2. Structural Tokenizer (with Graded Numeric Constraint Tokens)
# ---------------------------------------------------------------------------
def _scale_bucket(value: int | float) -> str:
    av = abs(value)
    if av < 100:
        return "small"
    if av < 10_000:
        return "medium"
    return "large"


def extract_tokens(
    obj: Any,
    path: str = "$",
    graded_constraints: bool = True,
    ignore_edge_placeholder: bool = False,
) -> set[str]:
    """
    Deterministic structural tokenizer covering properties, types, required,
    constraints (with optional graded sign/scale tokens), items, definitions/$defs,
    allOf/anyOf/oneOf, enum, additionalProperties, and $ref.
    """
    tokens: set[str] = set()
    if isinstance(obj, dict):
        for k, v in obj.items():
            if k in SKIP_METADATA_KEYS:
                continue
            if ignore_edge_placeholder and k == "$ref" and v == "<edge>":
                continue
            key_path = f"{path}.{k}"
            if k == "required" and isinstance(v, list):
                for req in v:
                    tokens.add(f"{path}.required:{canon_scalar(req)}")
            elif k in ("properties", "definitions", "$defs") and isinstance(v, dict):
                for prop_name, prop_val in v.items():
                    tokens.add(f"{key_path}:{prop_name}")
                    tokens.update(
                        extract_tokens(
                            prop_val,
                            f"{key_path}.{prop_name}",
                            graded_constraints=graded_constraints,
                            ignore_edge_placeholder=ignore_edge_placeholder,
                        )
                    )
            elif k in ("allOf", "anyOf", "oneOf") and isinstance(v, list):
                tokens.add(f"{key_path}:count={len(v)}")
                for idx, sub in enumerate(v):
                    tokens.update(
                        extract_tokens(
                            sub,
                            f"{key_path}[{idx}]",
                            graded_constraints=graded_constraints,
                            ignore_edge_placeholder=ignore_edge_placeholder,
                        )
                    )
            elif k == "enum" and isinstance(v, list):
                tokens.add(f"{key_path}:present")
                for item in v:
                    tokens.add(f"{key_path}={canon_scalar(item)}")
            elif (
                k in NUMERIC_CONSTRAINT_KEYS
                and not isinstance(v, bool)
                and isinstance(v, (int, float))
            ):
                tokens.add(f"{key_path}:present")
                if graded_constraints:
                    sign = "neg" if v < 0 else "nonneg"
                    tokens.add(f"{key_path}:sign={sign}")
                    tokens.add(f"{key_path}:scale={_scale_bucket(v)}")
                tokens.add(f"{key_path}={canon_scalar(v)}")
            elif isinstance(v, (dict, list)):
                tokens.add(f"{key_path}:present")
                tokens.update(
                    extract_tokens(
                        v,
                        key_path,
                        graded_constraints=graded_constraints,
                        ignore_edge_placeholder=ignore_edge_placeholder,
                    )
                )
            else:
                tokens.add(f"{key_path}:present")
                tokens.add(f"{key_path}={canon_scalar(v)}")
    elif isinstance(obj, list):
        for idx, item in enumerate(obj):
            if isinstance(item, (dict, list)):
                tokens.update(
                    extract_tokens(
                        item,
                        f"{path}[{idx}]",
                        graded_constraints=graded_constraints,
                        ignore_edge_placeholder=ignore_edge_placeholder,
                    )
                )
            else:
                tokens.add(f"{path}[]={canon_scalar(item)}")

    if path == "$" and not tokens:
        tokens.add("__empty__")
    return tokens


def exact_jaccard(a: set[str], b: set[str]) -> float:
    if not a and not b:
        return 1.0
    union = len(a | b)
    return len(a & b) / union if union else 0.0


# ---------------------------------------------------------------------------
# 3. Hashing Helpers (SHA-256 Deterministic, Native in Python & .NET 10)
# ---------------------------------------------------------------------------
_UNPACK_U64 = struct.Struct("<Q").unpack_from


def hash64(token: str, salt: int) -> int:
    """64-bit little-endian unsigned hash from SHA-256('42:<salt>:<token>')."""
    digest = hashlib.sha256(f"{SEED}:{salt}:{token}".encode("utf-8")).digest()
    return _UNPACK_U64(digest)[0]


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


def pack_nibbles_b64(slots: list[int]) -> str:
    """Pack b=4 slots into bytes (low nibble = even slot, high nibble = odd slot)."""
    byte_arr = bytearray((len(slots) + 1) // 2)
    for j in range(len(byte_arr)):
        lo = slots[2 * j] & 0x0F
        hi = (slots[2 * j + 1] & 0x0F) if (2 * j + 1 < len(slots)) else 0
        byte_arr[j] = lo | (hi << 4)
    return base64.urlsafe_b64encode(bytes(byte_arr)).decode("ascii").rstrip("=")


def unpack_nibbles_b64(s: str, k: int) -> list[int]:
    pad = "=" * ((4 - len(s) % 4) % 4)
    raw = base64.urlsafe_b64decode(s + pad)
    slots: list[int] = []
    for i in range(k):
        byte_val = raw[i // 2]
        slots.append((byte_val & 0x0F) if (i % 2 == 0) else ((byte_val >> 4) & 0x0F))
    return slots


# ---------------------------------------------------------------------------
# 4. Compact Fingerprinting Algorithms (Format: <11-char exact>:<sig>)
# ---------------------------------------------------------------------------
def split_fp(fp: str) -> tuple[str, str]:
    exact, sig = fp.split(":", 1)
    return exact, sig


def cap_non_exact(sim: float) -> float:
    """Enforce Juan's Rule 2: 100% ONLY when exact hashes match."""
    return min(max(sim, 0.0), 0.999)


def _sig_bit_budget(exact_len: int, max_chars: int) -> int:
    sig_chars = max_chars - exact_len - 1
    return ((sig_chars * 6) // 8) * 8


# --- A. Standard 32-bit MinHash (Baseline) ---
def fp_minhash32(obj: Any, tokens: set[str], max_chars: int = MAX_CHARS) -> str:
    toks = tokens or {"__empty__"}
    ex = exact_hash_prefix(obj)
    num_bytes = _sig_bit_budget(len(ex), max_chars) // 8
    k = num_bytes // 4
    mins = [
        min(hash64(t, i) & 0xFFFFFFFF for t in toks).to_bytes(4, "little")
        for i in range(k)
    ]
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
def fp_bbit_minhash(
    obj: Any, tokens: set[str], b: int = 4, max_chars: int = MAX_CHARS
) -> str:
    toks = tokens or {"__empty__"}
    tok_bytes = [t.encode("utf-8") for t in toks]
    ex = exact_hash_prefix(obj)
    total_bits = _sig_bit_budget(len(ex), max_chars)
    k = total_bits // b
    mask = (1 << b) - 1
    sha256 = hashlib.sha256
    unpack_u64 = _UNPACK_U64
    if b == 4:
        slots = []
        for i in range(k):
            prefix = f"{SEED}:{i}:".encode("ascii")
            slots.append(min(unpack_u64(sha256(prefix + tb).digest())[0] for tb in tok_bytes) & mask)
        sig = pack_nibbles_b64(slots)
    else:
        bits: list[int] = []
        for i in range(k):
            prefix = f"{SEED}:{i}:".encode("ascii")
            m = min(unpack_u64(sha256(prefix + tb).digest())[0] for tb in tok_bytes) & mask
            for bit_idx in range(b):
                bits.append((m >> bit_idx) & 1)
        sig = pack_bits_b64(bits)
    fp = f"{ex}:{sig}"
    assert len(fp) <= max_chars, f"Length {len(fp)} > {max_chars}"
    return fp


def sim_bbit_minhash(
    fp_a: str, fp_b: str, b: int = 4, max_chars: int = MAX_CHARS
) -> float:
    ex_a, sig_a = split_fp(fp_a)
    ex_b, sig_b = split_fp(fp_b)
    if ex_a == ex_b:
        return 1.0
    total_bits = _sig_bit_budget(len(ex_a), max_chars)
    k = total_bits // b
    if b == 4:
        slots_a = unpack_nibbles_b64(sig_a, k)
        slots_b = unpack_nibbles_b64(sig_b, k)
        matches = sum(1 for a, b_val in zip(slots_a, slots_b) if a == b_val)
    else:
        bits_a = unpack_bits_b64(sig_a, k * b)
        bits_b = unpack_bits_b64(sig_b, k * b)
        matches = sum(
            1
            for i in range(k)
            if bits_a[i * b : (i + 1) * b] == bits_b[i * b : (i + 1) * b]
        )
    p_match = matches / k if k else 0.0
    est = (p_match - (2**-b)) / (1.0 - (2**-b))
    return cap_non_exact(est)


# --- C. Densified One-Permutation Hashing (OPH) + b-bit ---
def fp_oph_bbit(
    obj: Any, tokens: set[str], b: int = 4, max_chars: int = MAX_CHARS
) -> str:
    toks = tokens or {"__empty__"}
    ex = exact_hash_prefix(obj)
    total_bits = _sig_bit_budget(len(ex), max_chars)
    k = total_bits // b
    buckets: list[int | None] = [None] * k
    for t in toks:
        h = hash64(t, 99991)
        idx = h % k
        val = h // k
        if buckets[idx] is None or val < buckets[idx]:
            buckets[idx] = val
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
    slots = [(v or 0) & mask for v in buckets]
    if b == 4:
        sig = pack_nibbles_b64(slots)
    else:
        bits = [(m >> bit_idx) & 1 for m in slots for bit_idx in range(b)]
        sig = pack_bits_b64(bits)
    fp = f"{ex}:{sig}"
    assert len(fp) <= max_chars, f"Length {len(fp)} > {max_chars}"
    return fp


# --- D. SimHash ---
def fp_simhash(obj: Any, tokens: set[str], max_chars: int = MAX_CHARS) -> str:
    toks = tokens or {"__empty__"}
    ex = exact_hash_prefix(obj)
    num_bits = _sig_bit_budget(len(ex), max_chars)
    weights = [0] * num_bits
    chunks = (num_bits + 63) // 64
    for t in toks:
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


def sim_simhash(fp_a: str, fp_b: str, max_chars: int = MAX_CHARS) -> float:
    ex_a, sig_a = split_fp(fp_a)
    ex_b, sig_b = split_fp(fp_b)
    if ex_a == ex_b:
        return 1.0
    num_bits = _sig_bit_budget(len(ex_a), max_chars)
    bits_a = unpack_bits_b64(sig_a, num_bits)
    bits_b = unpack_bits_b64(sig_b, num_bits)
    hamming = sum(1 for a, b in zip(bits_a, bits_b) if a != b)
    sim = 1.0 - (hamming / num_bits)
    return cap_non_exact(sim)


# ---------------------------------------------------------------------------
# 5. Blaze Canonical Format v1.0 Graph Adapter (Node-ID Independent)
# ---------------------------------------------------------------------------
def build_canonical_blaze_graph(serialized: dict[str, Any]) -> tuple[dict[str, Any], set[str], list[tuple[Any, set[str]]]]:
    """
    Convert serialize_nodes.py Format v1.0 output:
      {"file", "format_version", "root": "<id>", "nodes": {"<id>": "<json>"}, "edges": [...]}
    into:
      1. canonical_obj: node-ID-independent dict for exact equality hashing
      2. whole_tokens: structured JSON + edge tokens for whole-schema fingerprinting
      3. node_items: list of (node_obj, node_tokens) for per-node fingerprinting
    """
    nodes_raw = serialized.get("nodes", {})
    if not isinstance(nodes_raw, dict):
        raise TypeError(
            f"Expected serialized['nodes'] to be a dict (Format v1.0), got {type(nodes_raw).__name__}"
        )
    root_id = serialized["root"]
    if not isinstance(root_id, str) or root_id not in nodes_raw:
        raise ValueError(f"Expected serialized['root'] to be a valid node id key, got {root_id!r}")

    edges = serialized.get("edges", [])
    root_content = nodes_raw[root_id]
    sorted_nodes = sorted(nodes_raw.values())
    resolved_edges = sorted(
        [
            nodes_raw.get(e["from"], e["from"]),
            e["relation"],
            e.get("required"),
            nodes_raw.get(e["to"], e["to"]),
        ]
        for e in edges
    )
    canonical_obj = {
        "root": root_content,
        "nodes": sorted_nodes,
        "edges": resolved_edges,
    }

    parsed_nodes = {nid: json.loads(nstr) for nid, nstr in nodes_raw.items()}
    whole_tokens: set[str] = set()

    # Structural tokens per node (role-tagged as root vs subnode, independent of node ID)
    for nid, n_obj in parsed_nodes.items():
        prefix = "root" if nid == root_id else "sub"
        n_toks = extract_tokens(
            n_obj, graded_constraints=True, ignore_edge_placeholder=True
        )
        whole_tokens.update(f"{prefix}|{t}" for t in n_toks)

    # Edge-context tokens (independent of numeric node IDs)
    for e in edges:
        rel = e["relation"]
        whole_tokens.add(f"edge:rel={rel}")
        if "required" in e and e["required"] is not None:
            whole_tokens.add(f"edge:req:{rel}={canon_scalar(e['required'])}")
        if e["to"] not in parsed_nodes:
            whole_tokens.add(f"edge_ext:{rel}={e['to']}")

    if not whole_tokens:
        whole_tokens.add("__empty__")

    node_items: list[tuple[Any, set[str]]] = []
    for nid in sorted(parsed_nodes):
        n_obj = parsed_nodes[nid]
        n_toks = extract_tokens(
            n_obj, graded_constraints=True, ignore_edge_placeholder=True
        )
        # Attach incoming edge relations so identical empty/leaf nodes retain role context
        for e in edges:
            if e["to"] == nid:
                n_toks.add(f"in_rel={e['relation']}")
                if "required" in e and e["required"] is not None:
                    n_toks.add(f"in_req={canon_scalar(e['required'])}")
        node_items.append((n_obj, n_toks))

    return canonical_obj, whole_tokens, node_items


# ---------------------------------------------------------------------------
# 6. Sanity Guard & Metadata Helpers
# ---------------------------------------------------------------------------
def assert_experiment_sanity(
    experiment_name: str,
    fingerprints: list[str],
    scores: list[float],
    expected_non_identical: bool = True,
) -> None:
    """
    Fail with non-zero exit if all fingerprints collapse to one value or all
    pair scores collapse to the exact same number (e.g. 100.00% on every pair).
    """
    if len(fingerprints) >= 2 and len(set(fingerprints)) == 1:
        print(
            f"[SANITY GUARD FAILED] {experiment_name}: all {len(fingerprints)} fingerprints are identical ({fingerprints[0]}).",
            file=sys.stderr,
        )
        sys.exit(1)
    if expected_non_identical and len(scores) >= 2 and len({round(s, 6) for s in scores}) == 1:
        print(
            f"[SANITY GUARD FAILED] {experiment_name}: all {len(scores)} pair scores are identical ({scores[0]*100:.2f}%).",
            file=sys.stderr,
        )
        sys.exit(1)


def get_git_commit() -> str:
    try:
        return subprocess.check_output(
            ["git", "rev-parse", "--short", "HEAD"], cwd=REPO_ROOT, text=True
        ).strip()
    except Exception:
        return "unknown"


def get_blaze_commit() -> str:
    try:
        out = subprocess.check_output(
            ["git", "submodule", "status", "third_party/blaze"],
            cwd=REPO_ROOT,
            text=True,
        ).strip()
        if out:
            return out.lstrip("+-U ").split()[0]
    except Exception:
        pass
    p = BLAZE_DIR / "BLAZE_COMMIT.txt"
    if p.exists():
        for line in p.read_text(encoding="utf-8").splitlines():
            if line.lower().startswith("blaze commit:"):
                return line.split(":", 1)[1].strip()
    return "unknown"


# ---------------------------------------------------------------------------
# 7. Experiments
# ---------------------------------------------------------------------------
def run_experiment_1(pairs: list[dict[str, Any]], schemas: dict[str, Any]) -> None:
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
        collected_fps: list[str] = []
        collected_scores: list[float] = []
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
                fp_a, fp_b = fp_fn(sa, ta, L), fp_fn(sb, tb, L)
                est = sim_fn(fp_a, fp_b, L)
                if L == 100:
                    collected_fps.extend([fp_a, fp_b])
                    collected_scores.append(est)
                errs.append(abs(true_j - est))
            maes.append(sum(errs) / len(errs) if errs else 0.0)

        assert_experiment_sanity(f"Experiment 1 ({name})", collected_fps, collected_scores)
        s_min = sim_fn(fp_fn(min0, t_min0, 100), fp_fn(min18, t_min18, 100), 100)
        row = (
            f"{name:<20} | "
            + " | ".join(f"{m:8.4f}" for m in maes)
            + f" | {s_min*100:6.2f}% (Jaccard={j_min*100:.2f}%)"
        )
        print(row)


def run_experiment_2() -> None:
    sys.path.insert(0, str(BLAZE_DIR))
    from serialize_nodes import serialize_file

    print(
        "\n[EXPERIMENT 2] Blaze Canonical Format v1.0: Whole-Schema vs. Per-Node (L=100, bBit-MinHash b=4)"
    )
    canon_dir = BLAZE_DIR / "schemas"
    test_pairs = [
        ("01-basic.canonical.json", "02-reordered.canonical.json", "Identical after canonicalization"),
        ("01-basic.canonical.json", "03-renamed.canonical.json", "Property renamed"),
        ("01-basic.canonical.json", "17-min-changed.canonical.json", "Small constraint change"),
        ("01-basic.canonical.json", "18-prop-added.canonical.json", "Property added"),
        ("01-basic.canonical.json", "19-prop-removed.canonical.json", "Property removed"),
        ("05-with-ref.canonical.json", "06-inline.canonical.json", "$ref vs inline (v1.0 keeps $ref shape distinct)"),
        ("16a-integer.canonical.json", "16b-number.canonical.json", "integer vs number"),
        ("01-basic.canonical.json", "09-unrelated.canonical.json", "Unrelated"),
    ]
    print(
        f"{'Pair':<48} | {'Whole-Schema':<12} | {'Per-Node Avg':<12} | {'Nodes(A/B)':<10} | Note"
    )
    print("-" * 130)

    whole_fps: list[str] = []
    whole_scores: list[float] = []
    node_scores: list[float] = []

    for fa, fb, note in test_pairs:
        pa, pb = canon_dir / fa, canon_dir / fb
        if not pa.exists() or not pb.exists():
            continue
        sa = serialize_file(str(pa))
        sb = serialize_file(str(pb))

        canon_a, whole_tok_a, nodes_a = build_canonical_blaze_graph(sa)
        canon_b, whole_tok_b, nodes_b = build_canonical_blaze_graph(sb)

        wa = fp_bbit_minhash(canon_a, whole_tok_a, b=4, max_chars=MAX_CHARS)
        wb = fp_bbit_minhash(canon_b, whole_tok_b, b=4, max_chars=MAX_CHARS)
        whole_sim = sim_bbit_minhash(wa, wb, b=4, max_chars=MAX_CHARS)

        fps_a = [
            fp_bbit_minhash(n_obj, n_toks, b=4, max_chars=MAX_CHARS)
            for n_obj, n_toks in nodes_a
        ]
        fps_b = [
            fp_bbit_minhash(n_obj, n_toks, b=4, max_chars=MAX_CHARS)
            for n_obj, n_toks in nodes_b
        ]
        if exact_hash_prefix(canon_a) == exact_hash_prefix(canon_b):
            node_sim = 1.0
        elif fps_a and fps_b:
            score_ab = sum(
                max(sim_bbit_minhash(a, b, 4, MAX_CHARS) for b in fps_b) for a in fps_a
            ) / len(fps_a)
            score_ba = sum(
                max(sim_bbit_minhash(b, a, 4, MAX_CHARS) for a in fps_a) for b in fps_b
            ) / len(fps_b)
            node_sim = cap_non_exact((score_ab + score_ba) / 2.0)
        else:
            node_sim = 0.0

        whole_fps.extend([wa, wb])
        whole_scores.append(whole_sim)
        node_scores.append(node_sim)

        nodes_col = f"{len(fps_a)}/{len(fps_b)}"
        print(
            f"{fa[:22]} vs {fb[:22]:<22} | {whole_sim*100:10.2f}% | {node_sim*100:10.2f}% | {nodes_col:<10} | {note}"
        )

    assert_experiment_sanity("Experiment 2 (Whole-Schema)", whole_fps, whole_scores)
    assert_experiment_sanity("Experiment 2 (Per-Node)", whole_fps, node_scores)


def _make_user_schema(num_extra_props: int, age_min: int, max_len: int = 50) -> dict[str, Any]:
    props: dict[str, Any] = {
        "name": {"type": "string", "minLength": 1, "maxLength": max_len},
        "age": {"type": "integer", "minimum": age_min, "maximum": 130},
    }
    for i in range(num_extra_props):
        props[f"field_{i:02d}"] = {"type": "string", "minLength": 0, "maxLength": 100}
    return {
        "$schema": "https://json-schema.org/draft/2020-12/schema",
        "type": "object",
        "properties": props,
        "required": ["name", "age"],
        "additionalProperties": False,
    }


def run_experiment_3_constraints(schemas: dict[str, Any]) -> None:
    """
    Validate Juan's constraint-change rule (>90% and <100%) across tiny vs.
    realistic schemas and plain vs. graded constraint tokens.
    """
    print(
        "\n[EXPERIMENT 3] Constraint Sensitivity (Plain vs. Graded Tokens, L=100, bBit-MinHash b=4)"
    )

    nested_a = schemas["nested-profile-a.json"]
    nested_b = json.loads(json.dumps(nested_a))
    nested_b["properties"]["profile"]["properties"]["displayName"]["maxLength"] = 80
    nested_a_maxlen = json.loads(json.dumps(nested_a))
    nested_a_maxlen["properties"]["profile"]["properties"]["displayName"]["maxLength"] = 40

    cases = [
        (
            "Tiny 2-prop (min:0 vs 18)",
            {
                "type": "object",
                "properties": {
                    "name": {"type": "string"},
                    "age": {"type": "integer", "minimum": 0},
                },
                "required": ["name"],
            },
            {
                "type": "object",
                "properties": {
                    "name": {"type": "string"},
                    "age": {"type": "integer", "minimum": 18},
                },
                "required": ["name"],
            },
        ),
        (
            "Dataset person (no min vs min:18)",
            schemas["person-a.json"],
            schemas["person-age-minimum-18.json"],
        ),
        (
            "5-prop user (min:0 vs 18)",
            _make_user_schema(3, age_min=0),
            _make_user_schema(3, age_min=18),
        ),
        (
            "10-prop user (min:0 vs 18)",
            _make_user_schema(8, age_min=0),
            _make_user_schema(8, age_min=18),
        ),
        (
            "10-prop user (max:130 vs 120)",
            _make_user_schema(8, age_min=0),
            {
                **_make_user_schema(8, age_min=0),
                "properties": {
                    **_make_user_schema(8, age_min=0)["properties"],
                    "age": {"type": "integer", "minimum": 0, "maximum": 120},
                },
            },
        ),
        (
            "10-prop user (maxLen:50 vs 100)",
            _make_user_schema(8, age_min=0, max_len=50),
            _make_user_schema(8, age_min=0, max_len=100),
        ),
        (
            "Nested profile (maxLen:40 vs 80)",
            nested_a_maxlen,
            nested_b,
        ),
        (
            "10-prop user (enum 3 vs 4 vals)",
            {
                **_make_user_schema(8, age_min=0),
                "properties": {
                    **_make_user_schema(8, age_min=0)["properties"],
                    "role": {"type": "string", "enum": ["user", "admin", "guest"]},
                },
            },
            {
                **_make_user_schema(8, age_min=0),
                "properties": {
                    **_make_user_schema(8, age_min=0)["properties"],
                    "role": {"type": "string", "enum": ["user", "admin", "guest", "auditor"]},
                },
            },
        ),
    ]

    print(
        f"{'Case':<34} | {'Tok(A/B)':<9} | {'Plain Jacc':<10} | {'Plain Est':<9} | {'Graded Jacc':<11} | {'Graded Est':<10} | Pass >90%?"
    )
    print("-" * 116)

    graded_scores: list[float] = []
    graded_fps: list[str] = []

    for label, sa, sb in cases:
        pta = extract_tokens(sa, graded_constraints=False)
        ptb = extract_tokens(sb, graded_constraints=False)
        pj = exact_jaccard(pta, ptb)
        p_est = sim_bbit_minhash(
            fp_bbit_minhash(sa, pta, 4, MAX_CHARS),
            fp_bbit_minhash(sb, ptb, 4, MAX_CHARS),
            4,
            MAX_CHARS,
        )

        gta = extract_tokens(sa, graded_constraints=True)
        gtb = extract_tokens(sb, graded_constraints=True)
        gj = exact_jaccard(gta, gtb)
        fpa = fp_bbit_minhash(sa, gta, 4, MAX_CHARS)
        fpb = fp_bbit_minhash(sb, gtb, 4, MAX_CHARS)
        g_est = sim_bbit_minhash(fpa, fpb, 4, MAX_CHARS)

        graded_fps.extend([fpa, fpb])
        graded_scores.append(g_est)
        passes = "YES" if 0.90 < g_est < 1.0 else "NO"
        print(
            f"{label:<34} | {len(gta):>3}/{len(gtb):<5} | {pj*100:8.2f}% | {p_est*100:7.2f}% | {gj*100:9.2f}% | {g_est*100:8.2f}% | {passes}"
        )

    assert_experiment_sanity("Experiment 3 (Constraints)", graded_fps, graded_scores)


def main() -> None:
    parser = argparse.ArgumentParser(description="Phase 3 Compact Fingerprinting Benchmark")
    parser.add_argument(
        "--verify-guard",
        action="store_true",
        help="Simulate the broken identical-score Experiment 2 output to verify non-zero exit.",
    )
    args = parser.parse_args()

    if args.verify_guard:
        print("Simulating broken Experiment 2 output (all pairs = 100.00%)...")
        assert_experiment_sanity(
            "Experiment 2 (Simulated Broken)",
            ["0:abc"] * 16,
            [1.0] * 8,
        )
        return

    print("=" * 72)
    print("PHASE 3 COMPACT FINGERPRINTING BENCHMARK")
    print(f"Algorithm   : {ALGO_VERSION} (SHA-256 + 4-bit MinHash, K=132)")
    print(f"Repo Commit : {get_git_commit()}")
    print(f"Blaze Commit: {get_blaze_commit()}")
    print(f"Seed        : {SEED}")
    print(f"Command     : python {' '.join(sys.argv)}")
    print("=" * 72)

    pairs_file = DATASET_DIR / "labelled-pairs.json"
    pairs_data = json.loads(pairs_file.read_text(encoding="utf-8"))
    pairs = pairs_data if isinstance(pairs_data, list) else pairs_data.get("pairs", [])

    schemas: dict[str, Any] = {}
    for p in sorted((DATASET_DIR / "schemas").glob("*.json")):
        if p.stat().st_size > 0:
            schemas[p.name] = json.loads(p.read_text(encoding="utf-8"))

    run_experiment_1(pairs, schemas)
    run_experiment_2()
    run_experiment_3_constraints(schemas)


if __name__ == "__main__":
    main()
