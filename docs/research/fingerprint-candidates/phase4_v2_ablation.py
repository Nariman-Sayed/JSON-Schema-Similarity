#!/usr/bin/env python3
"""
Phase 4: One-at-a-Time Token & Canonicalization Ablations for compact-bbit-minhash-v2

Keeps compact-bbit-minhash-v1 (phase3_benchmark.py & golden_fingerprints.json)
completely frozen and untouched. Evaluates isolated candidate changes:
  - T1: Sort unordered arrays (required, enum, array-valued type) in canonical form
  - T2: Order-independent allOf/anyOf/oneOf branches + trivial single-element allOf unwrap
  - T3: Cycle-safe local $ref resolution ($defs/definitions) + drop resolved containers
  - T4: Trim redundant :present tokens on non-constraint scalar leaves
  - Combined: T1+T2+T3 and T1+T2+T3+T4

Also runs automated Phase 4 pre-submit checks:
  - Length <= 100 chars for every fingerprint
  - Determinism across two independent runs
  - Self-comparison == 100.00%, changed minimum/type/pattern < 100.00%
  - Frozen v1 golden_fingerprints.json (23 schemas + 15 pairs) still passes with 0 mismatches
  - Sanity guard against collapsed fingerprints/scores
"""

from __future__ import annotations

import copy
import json
import sys
from pathlib import Path
from typing import Any

SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parents[2]
DATASET_DIR = REPO_ROOT / "docs" / "research" / "dataset"
MOHAMMED_SCHEMAS_DIR = (
    REPO_ROOT
    / "docs"
    / "research"
    / "graph-representation-structural-features"
    / "Schemas"
    / "schemas"
)
GOLDEN_V1_PATH = SCRIPT_DIR / "golden_fingerprints.json"

sys.path.insert(0, str(SCRIPT_DIR))
import phase3_benchmark as v1  # noqa: E402

UNORDERED_ARRAY_KEYS = frozenset({"required", "enum", "type"})
COMBINATOR_KEYS = frozenset({"allOf", "anyOf", "oneOf"})
MAX_REF_DEPTH = 32


# ---------------------------------------------------------------------------
# 1. Local Pointer Resolution (T3 — Cycle-Safe)
# ---------------------------------------------------------------------------
def _unescape_pointer(token: str) -> str:
    return token.replace("~1", "/").replace("~0", "~")


def _lookup_local_pointer(root: dict[str, Any], pointer: str) -> Any | None:
    if not (pointer.startswith("#/$defs/") or pointer.startswith("#/definitions/")):
        return None
    parts = pointer[2:].split("/")
    cur: Any = root
    for part in parts:
        key = _unescape_pointer(part)
        if isinstance(cur, dict) and key in cur:
            cur = cur[key]
        else:
            return None
    return cur


def _resolve_refs(
    node: Any,
    root: dict[str, Any],
    visiting: frozenset[str] = frozenset(),
    depth: int = 0,
) -> Any:
    if depth > MAX_REF_DEPTH:
        return {"$ref": "<depth-limit>"}
    if isinstance(node, list):
        return [_resolve_refs(item, root, visiting, depth + 1) for item in node]
    if not isinstance(node, dict):
        return node

    ref = node.get("$ref")
    if isinstance(ref, str):
        target = _lookup_local_pointer(root, ref)
        if target is not None:
            if ref in visiting:
                resolved_target: Any = {"$ref": "<cycle>"}
            else:
                resolved_target = _resolve_refs(
                    copy.deepcopy(target), root, visiting | {ref}, depth + 1
                )
            siblings = {
                k: _resolve_refs(v, root, visiting, depth + 1)
                for k, v in node.items()
                if k != "$ref"
            }
            if not siblings:
                return resolved_target
            if isinstance(resolved_target, dict):
                merged = dict(resolved_target)
                conflicts: dict[str, Any] = {}
                for sk, sv in siblings.items():
                    if sk in merged and merged[sk] != sv:
                        conflicts[sk] = sv
                    else:
                        merged[sk] = sv
                if conflicts:
                    return {"allOf": [merged, conflicts]}
                return merged
            return {"allOf": [resolved_target, siblings]}

    return {
        k: _resolve_refs(v, root, visiting, depth + 1) for k, v in node.items()
    }


# ---------------------------------------------------------------------------
# 2. Configurable Canonicalizer (T1, T2, T3)
# ---------------------------------------------------------------------------
def canonicalize_schema(
    obj: Any,
    *,
    t1_sort_arrays: bool = False,
    t2_combinators: bool = False,
    t3_resolve_refs: bool = False,
) -> Any:
    cur = copy.deepcopy(obj)

    if t3_resolve_refs and isinstance(cur, dict):
        has_defs = "$defs" in cur or "definitions" in cur
        cur = _resolve_refs(cur, cur)
        if has_defs and isinstance(cur, dict):
            cur.pop("$defs", None)
            cur.pop("definitions", None)

    def _transform(node: Any) -> Any:
        if isinstance(node, list):
            return [_transform(item) for item in node]
        if not isinstance(node, dict):
            return node

        out: dict[str, Any] = {}
        for k, val in node.items():
            if t1_sort_arrays and k in UNORDERED_ARRAY_KEYS and isinstance(val, list):
                items = [_transform(x) for x in val]
                out[k] = sorted(items, key=lambda x: v1.canonical_json_str(x))
            elif t2_combinators and k in COMBINATOR_KEYS and isinstance(val, list):
                items = [_transform(x) for x in val]
                out[k] = sorted(items, key=lambda x: v1.canonical_json_str(x))
            else:
                out[k] = _transform(val)

        if t2_combinators and "allOf" in out and isinstance(out["allOf"], list):
            non_meta = [k for k in out if k not in v1.SKIP_METADATA_KEYS]
            if (
                non_meta == ["allOf"]
                and len(out["allOf"]) == 1
                and isinstance(out["allOf"][0], dict)
            ):
                inner = dict(out["allOf"][0])
                for mk in v1.SKIP_METADATA_KEYS:
                    if mk in out and mk not in inner:
                        inner[mk] = out[mk]
                return inner

        return out

    return _transform(cur)


# ---------------------------------------------------------------------------
# 3. Configurable Tokenizer (T2 combinator paths, T4 trim scalar :present)
# ---------------------------------------------------------------------------
def extract_tokens_v2(
    obj: Any,
    path: str = "$",
    *,
    t2_combinators: bool = False,
    t4_trim_present: bool = False,
) -> set[str]:
    tokens: set[str] = set()
    if isinstance(obj, dict):
        for k, val in obj.items():
            if k in v1.SKIP_METADATA_KEYS:
                continue
            key_path = f"{path}.{k}"
            if k == "required" and isinstance(val, list):
                for req in val:
                    tokens.add(f"{path}.required:{v1.canon_scalar(req)}")
            elif k in ("properties", "definitions", "$defs") and isinstance(val, dict):
                for prop_name, prop_val in val.items():
                    tokens.add(f"{key_path}:{prop_name}")
                    tokens.update(
                        extract_tokens_v2(
                            prop_val,
                            f"{key_path}.{prop_name}",
                            t2_combinators=t2_combinators,
                            t4_trim_present=t4_trim_present,
                        )
                    )
            elif k in COMBINATOR_KEYS and isinstance(val, list):
                tokens.add(f"{key_path}:count={len(val)}")
                for idx, sub in enumerate(val):
                    branch_path = f"{key_path}[*]" if t2_combinators else f"{key_path}[{idx}]"
                    tokens.update(
                        extract_tokens_v2(
                            sub,
                            branch_path,
                            t2_combinators=t2_combinators,
                            t4_trim_present=t4_trim_present,
                        )
                    )
            elif k == "enum" and isinstance(val, list):
                tokens.add(f"{key_path}:present")
                for item in val:
                    tokens.add(f"{key_path}={v1.canon_scalar(item)}")
            elif (
                k in v1.NUMERIC_CONSTRAINT_KEYS
                and not isinstance(val, bool)
                and isinstance(val, (int, float))
            ):
                tokens.add(f"{key_path}:present")
                sign = "neg" if val < 0 else "nonneg"
                tokens.add(f"{key_path}:sign={sign}")
                tokens.add(f"{key_path}:scale={v1._scale_bucket(val)}")
                tokens.add(f"{key_path}={v1.canon_scalar(val)}")
            elif isinstance(val, (dict, list)):
                tokens.add(f"{key_path}:present")
                tokens.update(
                    extract_tokens_v2(
                        val,
                        key_path,
                        t2_combinators=t2_combinators,
                        t4_trim_present=t4_trim_present,
                    )
                )
            else:
                if not t4_trim_present:
                    tokens.add(f"{key_path}:present")
                tokens.add(f"{key_path}={v1.canon_scalar(val)}")
    elif isinstance(obj, list):
        for idx, item in enumerate(obj):
            if isinstance(item, (dict, list)):
                tokens.update(
                    extract_tokens_v2(
                        item,
                        f"{path}[{idx}]",
                        t2_combinators=t2_combinators,
                        t4_trim_present=t4_trim_present,
                    )
                )
            else:
                tokens.add(f"{path}[]={v1.canon_scalar(item)}")

    if path == "$" and not tokens:
        tokens.add("__empty__")
    return tokens


# ---------------------------------------------------------------------------
# 4. Variant Definitions
# ---------------------------------------------------------------------------
VARIANTS: list[tuple[str, dict[str, bool]]] = [
    ("v1", {"t1_sort_arrays": False, "t2_combinators": False, "t3_resolve_refs": False, "t4_trim_present": False}),
    ("+T1", {"t1_sort_arrays": True, "t2_combinators": False, "t3_resolve_refs": False, "t4_trim_present": False}),
    ("+T2", {"t1_sort_arrays": False, "t2_combinators": True, "t3_resolve_refs": False, "t4_trim_present": False}),
    ("+T3", {"t1_sort_arrays": False, "t2_combinators": False, "t3_resolve_refs": True, "t4_trim_present": False}),
    ("+T4", {"t1_sort_arrays": False, "t2_combinators": False, "t3_resolve_refs": False, "t4_trim_present": True}),
    ("T1+2+3", {"t1_sort_arrays": True, "t2_combinators": True, "t3_resolve_refs": True, "t4_trim_present": False}),
    ("T1-4", {"t1_sort_arrays": True, "t2_combinators": True, "t3_resolve_refs": True, "t4_trim_present": True}),
]


def fingerprint_variant(obj: Any, flags: dict[str, bool]) -> tuple[str, set[str]]:
    canon = canonicalize_schema(
        obj,
        t1_sort_arrays=flags["t1_sort_arrays"],
        t2_combinators=flags["t2_combinators"],
        t3_resolve_refs=flags["t3_resolve_refs"],
    )
    toks = extract_tokens_v2(
        canon,
        t2_combinators=flags["t2_combinators"],
        t4_trim_present=flags["t4_trim_present"],
    )
    fp = v1.fp_bbit_minhash(canon, toks, b=4, max_chars=v1.MAX_CHARS)
    return fp, toks


# ---------------------------------------------------------------------------
# 5. Case Groups
# ---------------------------------------------------------------------------
def _make_5prop(
    *, age_min: int = 0, age_type: str = "integer", code_pattern: str = "^[A-Z]{3}$"
) -> dict[str, Any]:
    return {
        "$schema": "https://json-schema.org/draft/2020-12/schema",
        "type": "object",
        "properties": {
            "id": {"type": "string", "minLength": 1},
            "name": {"type": "string", "maxLength": 100},
            "age": {"type": age_type, "minimum": age_min, "maximum": 130},
            "code": {"type": "string", "pattern": code_pattern},
            "active": {"type": "boolean"},
        },
        "required": ["id", "name"],
        "additionalProperties": False,
    }


def load_case_groups() -> list[tuple[str, list[tuple[str, str, Any, Any]]]]:
    # Group A: Phase 2/3 shared labelled dataset
    pairs_data = json.loads((DATASET_DIR / "labelled-pairs.json").read_text(encoding="utf-8"))
    ds_schemas = {
        p.name: json.loads(p.read_text(encoding="utf-8"))
        for p in sorted((DATASET_DIR / "schemas").glob("*.json"))
        if p.stat().st_size > 0
    }
    group_a = [
        (
            pair["id"],
            pair["expected_relationship"],
            ds_schemas[pair["schema_a"]],
            ds_schemas[pair["schema_b"]],
        )
        for pair in pairs_data["pairs"]
    ]

    # Group B: Mohammed's Phase 3 structural pairs
    moh_pairs = [
        ("MOH-ALLOF", "very_similar", "allof.json", "allof-b.json"),
        ("MOH-ANYOF", "very_similar", "anyof.json", "anyof-b.json"),
        ("MOH-ONEOF", "very_similar", "oneof.json", "oneof-b.json"),
        ("MOH-ITEMS", "very_similar", "items.json", "items-b.json"),
    ]
    group_b = [
        (
            cid,
            rel,
            json.loads((MOHAMMED_SCHEMAS_DIR / fa).read_text(encoding="utf-8")),
            json.loads((MOHAMMED_SCHEMAS_DIR / fb).read_text(encoding="utf-8")),
        )
        for cid, rel, fa, fb in moh_pairs
    ]

    # Group C: Local Phase 4 pre-check cases (pre-Mohammed)
    base_5 = _make_5prop()
    group_c = [
        (
            "EQ-REQ-ORDER",
            "equivalent",
            {"type": "object", "properties": {"a": {"type": "string"}, "b": {"type": "integer"}}, "required": ["a", "b"]},
            {"type": "object", "properties": {"a": {"type": "string"}, "b": {"type": "integer"}}, "required": ["b", "a"]},
        ),
        (
            "EQ-ANYOF-ORDER",
            "equivalent",
            {"anyOf": [{"type": "string", "minLength": 1}, {"type": "integer", "minimum": 0}]},
            {"anyOf": [{"type": "integer", "minimum": 0}, {"type": "string", "minLength": 1}]},
        ),
        (
            "EQ-ONEOF-ORDER",
            "equivalent",
            {"oneOf": [{"type": "boolean"}, {"type": "number", "minimum": 1}]},
            {"oneOf": [{"type": "number", "minimum": 1}, {"type": "boolean"}]},
        ),
        (
            "EQ-ALLOF-WRAP",
            "equivalent",
            base_5,
            {"allOf": [copy.deepcopy(base_5)]},
        ),
        (
            "EQ-DEF-RENAME",
            "equivalent",
            {
                "type": "object",
                "properties": {"home": {"$ref": "#/$defs/Address"}},
                "$defs": {"Address": {"type": "object", "properties": {"city": {"type": "string"}}, "required": ["city"]}},
            },
            {
                "type": "object",
                "properties": {"home": {"$ref": "#/$defs/Location"}},
                "$defs": {"Location": {"type": "object", "properties": {"city": {"type": "string"}}, "required": ["city"]}},
            },
        ),
        (
            "DIFF-MIN",
            "very_similar",
            base_5,
            _make_5prop(age_min=18),
        ),
        (
            "DIFF-TYPE",
            "different_type",
            base_5,
            _make_5prop(age_type="string"),
        ),
        (
            "DIFF-PATTERN",
            "different_constraint",
            base_5,
            _make_5prop(code_pattern="^[0-9]{5}$"),
        ),
        (
            "DIFF-SAME-NAMES",
            "low_overlap",
            {
                "type": "object",
                "properties": {
                    "id": {"type": "string"},
                    "code": {"type": "string"},
                    "value": {"type": "number"},
                    "flag": {"type": "boolean"},
                    "meta": {"type": "object"},
                },
            },
            {
                "type": "object",
                "properties": {
                    "id": {"type": "integer"},
                    "code": {"type": "integer"},
                    "value": {"type": "string"},
                    "flag": {"type": "string"},
                    "meta": {"type": "array"},
                },
            },
        ),
    ]

    return [
        ("Group A — Phase 2/3 Dataset (labelled-pairs.json)", group_a),
        ("Group B — Mohammed Phase 3 Structural Pairs", group_b),
        ("Group C — Local Phase 4 Pre-Checks (pre-Mohammed)", group_c),
    ]


# ---------------------------------------------------------------------------
# 6. Automated Pre-Submit Checks
# ---------------------------------------------------------------------------
def verify_v1_golden_vectors() -> tuple[int, int]:
    golden = json.loads(GOLDEN_V1_PATH.read_text(encoding="utf-8"))
    actual_fps: dict[str, str] = {}
    for item in golden["schemas"]:
        obj = json.loads(item["raw_json"])
        toks = v1.extract_tokens(obj, graded_constraints=True)
        fp = v1.fp_bbit_minhash(obj, toks, b=4, max_chars=v1.MAX_CHARS)
        assert fp == item["fingerprint"], f"v1 golden mismatch for {item['id']}"
        assert len(fp) <= v1.MAX_CHARS
        actual_fps[item["id"]] = fp

    for pair in golden["pairs"]:
        sim_pct = v1.sim_bbit_minhash(
            actual_fps[pair["left_id"]], actual_fps[pair["right_id"]], b=4, max_chars=v1.MAX_CHARS
        ) * 100.0
        assert abs(sim_pct - pair["similarity_percent"]) < 1e-4, (
            f"v1 pair score mismatch for {pair['id']}: {sim_pct} vs {pair['similarity_percent']}"
        )
    return len(golden["schemas"]), len(golden["pairs"])


def main() -> None:
    print("=" * 108)
    print("PHASE 4: TOKEN & CANONICALIZATION ABLATIONS (compact-bbit-minhash-v1 FROZEN)")
    print(f"Repo Commit : {v1.get_git_commit()}")
    print(f"Blaze Commit: {v1.get_blaze_commit()}")
    print(f"Seed        : {v1.SEED}")
    print(f"Command     : python {' '.join(sys.argv)}")
    print("=" * 108)

    n_schemas, n_pairs = verify_v1_golden_vectors()
    print(f"[CHECK] Frozen v1 golden vectors: {n_schemas} schemas, {n_pairs} pairs — 0 mismatches")

    groups = load_case_groups()
    variant_names = [name for name, _ in VARIANTS]
    col_header = f"{'Case ID':<16} | {'Expected':<14} | " + " | ".join(f"{n:>7}" for n in variant_names)

    all_fps_by_variant: dict[str, list[str]] = {n: [] for n in variant_names}
    all_scores_by_variant: dict[str, list[float]] = {n: [] for n in variant_names}
    max_len_seen = 0

    for group_title, cases in groups:
        print(f"\n[{group_title}]")
        print(col_header)
        print("-" * len(col_header))
        for cid, rel, sa, sb in cases:
            row_scores = []
            for vname, flags in VARIANTS:
                fp_a, _ = fingerprint_variant(sa, flags)
                fp_b, _ = fingerprint_variant(sb, flags)
                # Determinism check (two separate runs)
                fp_a2, _ = fingerprint_variant(sa, flags)
                fp_b2, _ = fingerprint_variant(sb, flags)
                assert fp_a == fp_a2 and fp_b == fp_b2, f"Non-deterministic output on {cid} ({vname})"
                # Length check
                assert len(fp_a) <= v1.MAX_CHARS and len(fp_b) <= v1.MAX_CHARS
                max_len_seen = max(max_len_seen, len(fp_a), len(fp_b))
                # Self-comparison exactness check
                assert v1.sim_bbit_minhash(fp_a, fp_a, 4, v1.MAX_CHARS) == 1.0
                assert v1.sim_bbit_minhash(fp_b, fp_b, 4, v1.MAX_CHARS) == 1.0

                sim = v1.sim_bbit_minhash(fp_a, fp_b, 4, v1.MAX_CHARS)
                if cid in ("DIFF-MIN", "DIFF-TYPE", "DIFF-PATTERN", "DIFF-SAME-NAMES"):
                    assert sim < 1.0, f"{cid} ({vname}) unexpectedly scored 100%"

                all_fps_by_variant[vname].extend([fp_a, fp_b])
                all_scores_by_variant[vname].append(sim)
                row_scores.append(sim)

            print(
                f"{cid:<16} | {rel:<14} | "
                + " | ".join(f"{s*100:6.2f}%" for s in row_scores)
            )

    for vname in variant_names:
        v1.assert_experiment_sanity(
            f"Phase 4 Ablation ({vname})",
            all_fps_by_variant[vname],
            all_scores_by_variant[vname],
        )

    print(f"\n[CHECK] Max fingerprint length across all variants & cases: {max_len_seen} chars (limit: {v1.MAX_CHARS})")
    print("[CHECK] Determinism (2 runs), self-comparison == 100%, DIFF-* < 100%, and sanity guard: ALL PASSED")


if __name__ == "__main__":
    main()
