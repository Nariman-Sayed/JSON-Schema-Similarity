#!/usr/bin/env python3
"""
SchemaStore (1,033 files), Blaze Canonical Outputs, and Mohammed Token-Set Benchmark.

Supports comparing compact-bbit-minhash-v1 across three input modes:
  --schemastore-dir <dir>   Raw JSON Schema files (*.json)
  --canonical-dir <dir>     Blaze canonicalized outputs (*.canonical.json)
  --tokens-dir <dir>        Mohammed's exported token sets (*_features.json)
"""

from __future__ import annotations

import argparse
import base64
import concurrent.futures
import json
import os
import statistics
import sys
import time
from collections import defaultdict
from pathlib import Path
from typing import Any

SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parents[2]
BLAZE_DIR = REPO_ROOT / "docs" / "research" / "blaze-canonicalization"
DATASET_DIR = REPO_ROOT / "docs" / "research" / "dataset"

sys.path.insert(0, str(SCRIPT_DIR))
import phase3_benchmark as pb  # noqa: E402

# Precomputed nibble-match lookup table for byte XOR (x = byteA ^ byteB)
_XOR_NIBBLE_MATCH_LUT = [
    (1 if (x & 0x0F) == 0 else 0) + (1 if (x & 0xF0) == 0 else 0)
    for x in range(256)
]


def _decode_sig_bytes(fp: str) -> tuple[str, bytes]:
    ex, sig = pb.split_fp(fp)
    pad = "=" * ((4 - len(sig) % 4) % 4)
    return ex, base64.urlsafe_b64decode(sig + pad)


def fast_sim_bbit4(ex_a: str, bytes_a: bytes, ex_b: str, bytes_b: bytes) -> float:
    if ex_a == ex_b:
        return 1.0
    lut = _XOR_NIBBLE_MATCH_LUT
    matches = sum(lut[a ^ b] for a, b in zip(bytes_a, bytes_b))
    p_match = matches / 132.0
    return pb.cap_non_exact((p_match - 0.0625) / 0.9375)


def _fingerprint_one_raw_file(path_str: str) -> tuple[str, str | None, bytes | None, int, float, str | None]:
    p = Path(path_str)
    t0 = time.perf_counter()
    try:
        obj = json.loads(p.read_text(encoding="utf-8"))
        toks = pb.extract_tokens(obj, graded_constraints=True)
        fp = pb.fp_bbit_minhash(obj, toks, b=4, max_chars=100)
        assert len(fp) <= 100, f"{p.name}: length {len(fp)} > 100"
        ex, raw_sig = _decode_sig_bytes(fp)
        return (p.name, ex, raw_sig, len(fp), time.perf_counter() - t0, None)
    except Exception as exc:
        return (p.name, None, None, 0, time.perf_counter() - t0, str(exc))


def benchmark_raw_schemastore(ss_dir: Path) -> dict[str, Any]:
    files = sorted(ss_dir.glob("*.json"))
    t0 = time.perf_counter()
    fps: list[tuple[str, str, bytes, int]] = []
    errors: list[tuple[str, str]] = []
    exact_groups: dict[str, list[str]] = defaultdict(list)
    per_schema_times: list[float] = []

    file_strs = [str(p) for p in files]
    if len(file_strs) > 50:
        workers = min(8, os.cpu_count() or 4)
        with concurrent.futures.ProcessPoolExecutor(max_workers=workers) as pool:
            outcomes = list(pool.map(_fingerprint_one_raw_file, file_strs, chunksize=8))
    else:
        outcomes = [_fingerprint_one_raw_file(s) for s in file_strs]

    for name, ex, raw_sig, fp_len, dt, err in outcomes:
        per_schema_times.append(dt)
        if err is not None or ex is None or raw_sig is None:
            errors.append((name, err or "unknown error"))
            continue
        fps.append((name, ex, raw_sig, fp_len))
        exact_groups[ex].append(name)

    gen_sec = time.perf_counter() - t0
    dup_groups = [names for names in exact_groups.values() if len(names) > 1]

    # Sampled + LSH candidate pairwise evaluation
    # Use 22 bands x 6 nibbles (= 132 slots) to find all high-similarity pairs quickly,
    # plus a deterministic 10,000-pair sample for score distribution & comparison speed.
    t1 = time.perf_counter()
    buckets: dict[tuple[int, bytes], list[int]] = defaultdict(list)
    for idx, (_, _, raw_sig, _) in enumerate(fps):
        for band in range(22):
            # 6 nibbles = 3 bytes per band
            key = (band, raw_sig[3 * band : 3 * band + 3])
            buckets[key].append(idx)

    candidate_pairs: set[tuple[int, int]] = set()
    for idxs in buckets.values():
        if 1 < len(idxs) <= 50:
            for i in range(len(idxs)):
                for j in range(i + 1, len(idxs)):
                    a, b = idxs[i], idxs[j]
                    candidate_pairs.add((a, b) if a < b else (b, a))

    top_pairs: list[tuple[float, str, str]] = []
    for i, j in candidate_pairs:
        na, ex_a, ba, _ = fps[i]
        nb, ex_b, bb, _ = fps[j]
        sim = fast_sim_bbit4(ex_a, ba, ex_b, bb)
        top_pairs.append((sim, na, nb))
    top_pairs.sort(key=lambda x: (-x[0], x[1], x[2]))
    lsh_sec = time.perf_counter() - t1

    # Measure deterministic 10,000-pair background distribution & throughput
    n = len(fps)
    bg_scores: list[float] = []
    t2 = time.perf_counter()
    step = max(1, (n * (n - 1) // 2) // 10_000)
    pair_idx = 0
    for i in range(n):
        na, ex_a, ba, _ = fps[i]
        for j in range(i + 1, n):
            if pair_idx % step == 0 and len(bg_scores) < 10_000:
                nb, ex_b, bb, _ = fps[j]
                bg_scores.append(fast_sim_bbit4(ex_a, ba, ex_b, bb))
            pair_idx += 1
    comp_sec = time.perf_counter() - t2

    max_len = max((x[3] for x in fps), default=0)
    min_len = min((x[3] for x in fps), default=0)
    exact_100_count = sum(1 for s, _, _ in top_pairs if s == 1.0)
    non_exact_high = [(s, a, b) for s, a, b in top_pairs if s < 1.0][:15]

    return {
        "mode": "raw_schemastore",
        "dir": str(ss_dir),
        "total_files": len(files),
        "fingerprinted": len(fps),
        "errors": len(errors),
        "min_length": min_len,
        "max_length": max_len,
        "gen_total_sec": round(gen_sec, 4),
        "gen_ms_per_schema": round((sum(per_schema_times) / max(1, len(fps))) * 1000, 3),
        "exact_duplicate_groups": dup_groups,
        "lsh_candidate_pairs": len(candidate_pairs),
        "lsh_total_sec": round(lsh_sec, 4),
        "lsh_exact_100_pairs": exact_100_count,
        "bg_sample_size": len(bg_scores),
        "bg_mean": round(statistics.mean(bg_scores) * 100, 2) if bg_scores else 0.0,
        "bg_median": round(statistics.median(bg_scores) * 100, 2) if bg_scores else 0.0,
        "bg_p95": round(sorted(bg_scores)[int(0.95 * len(bg_scores))] * 100, 2) if bg_scores else 0.0,
        "comp_us_per_pair": round((comp_sec / max(1, len(bg_scores))) * 1e6, 2),
        "top_non_exact_pairs": [(round(s * 100, 2), a, b) for s, a, b in non_exact_high],
    }


def benchmark_canonical_dir(canon_dir: Path) -> dict[str, Any]:
    sys.path.insert(0, str(BLAZE_DIR))
    from serialize_nodes import serialize_file

    files = sorted(canon_dir.glob("*.canonical.json"))
    t0 = time.perf_counter()
    fps: list[tuple[str, str, bytes, int]] = []
    errors: list[tuple[str, str]] = []

    for p in files:
        try:
            ser = serialize_file(str(p))
            canon_obj, whole_toks, _ = pb.build_canonical_blaze_graph(ser)
            fp = pb.fp_bbit_minhash(canon_obj, whole_toks, b=4, max_chars=100)
            assert len(fp) <= 100
            ex, raw_sig = _decode_sig_bytes(fp)
            fps.append((p.name, ex, raw_sig, len(fp)))
        except Exception as exc:
            errors.append((p.name, str(exc)))

    gen_sec = time.perf_counter() - t0
    scores: list[tuple[float, str, str]] = []
    for i in range(len(fps)):
        na, ex_a, ba, _ = fps[i]
        for j in range(i + 1, len(fps)):
            nb, ex_b, bb, _ = fps[j]
            scores.append((fast_sim_bbit4(ex_a, ba, ex_b, bb), na, nb))
    scores.sort(key=lambda x: (-x[0], x[1], x[2]))

    return {
        "mode": "blaze_canonical",
        "dir": str(canon_dir),
        "total_files": len(files),
        "fingerprinted": len(fps),
        "errors": len(errors),
        "max_length": max((x[3] for x in fps), default=0),
        "gen_total_sec": round(gen_sec, 4),
        "gen_ms_per_schema": round((gen_sec / max(1, len(fps))) * 1000, 3),
        "total_pairs": len(scores),
        "exact_100_pairs": [(a, b) for s, a, b in scores if s == 1.0],
        "top_non_exact_pairs": [(round(s * 100, 2), a, b) for s, a, b in scores if s < 1.0][:10],
        "mean_pct": round(statistics.mean(s for s, _, _ in scores) * 100, 2) if scores else 0.0,
    }


def benchmark_tokens_dir(tokens_dir: Path) -> dict[str, Any]:
    files = sorted(tokens_dir.glob("*_features.json"))
    t0 = time.perf_counter()
    fps: dict[str, tuple[str, str, bytes, int]] = {}
    raw_sets: dict[str, set[str]] = {}

    for p in files:
        data = json.loads(p.read_text(encoding="utf-8"))
        feats = set(data.get("features", []))
        if not feats:
            feats = {"__empty__"}
        # Canonical representation of Mohammed's exported feature set for exactness
        canon_feats = sorted(feats)
        fp = pb.fp_bbit_minhash(canon_feats, feats, b=4, max_chars=100)
        assert len(fp) <= 100
        ex, raw_sig = _decode_sig_bytes(fp)
        key = p.name.replace("_features.json", ".json")
        fps[key] = (fp, ex, raw_sig, len(fp))
        raw_sets[key] = feats

    gen_sec = time.perf_counter() - t0

    # Score against dataset labelled-pairs.json when applicable
    pairs_file = DATASET_DIR / "labelled-pairs.json"
    pairs_data = json.loads(pairs_file.read_text(encoding="utf-8"))["pairs"]
    labelled_results = []
    for pair in pairs_data:
        a, b = pair["schema_a"], pair["schema_b"]
        if a in fps and b in fps:
            _, ex_a, ba, _ = fps[a]
            _, ex_b, bb, _ = fps[b]
            est = fast_sim_bbit4(ex_a, ba, ex_b, bb)
            jacc = pb.exact_jaccard(raw_sets[a], raw_sets[b])
            labelled_results.append(
                {
                    "id": pair["id"],
                    "relationship": pair["expected_relationship"],
                    "schema_a": a,
                    "schema_b": b,
                    "exact_jaccard_pct": round(jacc * 100, 2),
                    "compact_est_pct": round(est * 100, 2),
                }
            )

    return {
        "mode": "mohammed_tokens",
        "dir": str(tokens_dir),
        "total_files": len(files),
        "fingerprinted": len(fps),
        "max_length": max((v[3] for v in fps.values()), default=0),
        "gen_total_sec": round(gen_sec, 4),
        "gen_ms_per_schema": round((gen_sec / max(1, len(fps))) * 1000, 3),
        "labelled_pair_results": labelled_results,
    }


def main() -> None:
    parser = argparse.ArgumentParser(
        description="Benchmark compact-bbit-minhash-v1 on SchemaStore, Blaze canonical outputs, and Mohammed token sets."
    )
    parser.add_argument("--schemastore-dir", type=Path, help="Directory with raw SchemaStore *.json files")
    parser.add_argument("--canonical-dir", type=Path, help="Directory with Blaze *.canonical.json files")
    parser.add_argument("--tokens-dir", type=Path, help="Directory with Mohammed *_features.json files")
    parser.add_argument("--json-out", type=Path, help="Optional path to save JSON summary")
    args = parser.parse_args()

    if not any([args.schemastore_dir, args.canonical_dir, args.tokens_dir]):
        parser.error("Provide at least one of --schemastore-dir, --canonical-dir, or --tokens-dir")

    results: dict[str, Any] = {
        "repo_commit": pb.get_git_commit(),
        "blaze_commit": pb.get_blaze_commit(),
        "seed": pb.SEED,
        "runs": [],
    }

    if args.schemastore_dir:
        res = benchmark_raw_schemastore(args.schemastore_dir)
        results["runs"].append(res)
        print(f"\n[RAW SCHEMASTORE] dir={res['dir']}")
        print(
            f"  Files={res['total_files']}, Fingerprinted={res['fingerprinted']}, Errors={res['errors']}, "
            f"Length={res['min_length']}..{res['max_length']} chars"
        )
        print(
            f"  Gen time={res['gen_total_sec']}s ({res['gen_ms_per_schema']} ms/schema), "
            f"Comp time={res['comp_us_per_pair']} us/pair"
        )
        print(
            f"  Exact duplicate groups={len(res['exact_duplicate_groups'])} ({res['exact_duplicate_groups']}), "
            f"LSH candidate pairs={res['lsh_candidate_pairs']} (in {res['lsh_total_sec']}s), "
            f"LSH 100% pairs={res['lsh_exact_100_pairs']}"
        )
        print(
            f"  Background 10k-pair sample: mean={res['bg_mean']}%, median={res['bg_median']}%, p95={res['bg_p95']}%"
        )
        print("  Top non-exact LSH pairs:")
        for s, a, b in res["top_non_exact_pairs"]:
            print(f"    {s:6.2f}% | {a} <-> {b}")

    if args.canonical_dir:
        res = benchmark_canonical_dir(args.canonical_dir)
        results["runs"].append(res)
        print(f"\n[BLAZE CANONICAL] dir={res['dir']}")
        print(
            f"  Files={res['total_files']}, Fingerprinted={res['fingerprinted']}, Errors={res['errors']}, "
            f"MaxLen={res['max_length']}, Gen={res['gen_total_sec']}s ({res['gen_ms_per_schema']} ms/schema)"
        )
        print(
            f"  All-pairs={res['total_pairs']}, Mean={res['mean_pct']}%, Exact 100% pairs={res['exact_100_pairs']}"
        )
        print("  Top non-exact pairs:")
        for s, a, b in res["top_non_exact_pairs"]:
            print(f"    {s:6.2f}% | {a} <-> {b}")

    if args.tokens_dir:
        res = benchmark_tokens_dir(args.tokens_dir)
        results["runs"].append(res)
        print(f"\n[MOHAMMED TOKEN SETS] dir={res['dir']}")
        print(
            f"  Files={res['total_files']}, Fingerprinted={res['fingerprinted']}, MaxLen={res['max_length']}, "
            f"Gen={res['gen_total_sec']}s ({res['gen_ms_per_schema']} ms/schema)"
        )
        if res["labelled_pair_results"]:
            print("  Labelled pairs comparison:")
            for r in res["labelled_pair_results"]:
                print(
                    f"    {r['id']} ({r['relationship']:<12}) | ExactJ={r['exact_jaccard_pct']:6.2f}% | "
                    f"Compact={r['compact_est_pct']:6.2f}% | {r['schema_a']} vs {r['schema_b']}"
                )

    if args.json_out:
        args.json_out.write_text(json.dumps(results, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()

