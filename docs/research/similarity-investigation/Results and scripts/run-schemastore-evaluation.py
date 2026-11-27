import csv
import json
import sys
import time
import importlib.util
from pathlib import Path
from itertools import combinations


REPO = Path(r"D:\grad\JSON-Schema-Similarity")
SCHEMA_DIR = Path(r"D:\grad\schemastore\src\schemas\json")
PROTOTYPE = REPO / "docs/research/fingerprint-candidates/prototype_fingerprinters.py"
JACCARD_FILE = Path(__file__).parent / "src/baselines/jaccard.js"
OUT = Path(__file__).parent / "results/schemastore"

OUT.mkdir(parents=True, exist_ok=True)


spec = importlib.util.spec_from_file_location("prototype", PROTOTYPE)
prototype = importlib.util.module_from_spec(spec)
spec.loader.exec_module(prototype)

tokenize = prototype.tokenize_schema_syntactic
MinHash = prototype.MinHashFingerprinter
SimHash = prototype.SimHashFingerprinter
LSH = prototype.MinHashLSH


def extract_features(schema):
    nodes = set()
    edges = set()
    constraints = set()

    def visit(current, path="$", parent_type=None):
        if not isinstance(current, dict):
            return

        typ = current.get("type") or "any"
        nodes.add(f"node:{path}:{typ}")

        if parent_type is not None:
            edges.add(f"edge:{parent_type}->{path}:{typ}")

        constraint_keys = [
            "minLength", "maxLength", "minimum", "maximum",
            "exclusiveMinimum", "exclusiveMaximum", "minItems",
            "maxItems", "minProperties", "maxProperties",
            "pattern", "format", "enum", "const"
        ]

        for key in constraint_keys:
            if key in current:
                value = json.dumps(
                    current[key], separators=(",", ":"), ensure_ascii=False
                )
                constraints.add(f"constraint:{path}:{key}:{value}")

        if isinstance(current.get("required"), list):
            for name in current["required"]:
                constraints.add(f"required:{path}:{name}")

        if isinstance(current.get("properties"), dict):
            for name, child in current["properties"].items():
                child_path = f"{path}.{name}"
                nodes.add(f"property:{child_path}")
                edges.add(f"property-edge:{path}->{child_path}")
                visit(child, child_path, typ)

        if isinstance(current.get("items"), dict):
            child_path = f"{path}[]"
            nodes.add(f"items:{child_path}")
            edges.add(f"items-edge:{path}->{child_path}")
            visit(current["items"], child_path, typ)

        for key in ("$defs", "definitions"):
            if isinstance(current.get(key), dict):
                for name, child in current[key].items():
                    child_path = f"{path}.{key}.{name}"
                    nodes.add(f"definition:{child_path}")
                    edges.add(f"definition-edge:{path}->{child_path}")
                    visit(child, child_path, typ)

    visit(schema)
    return nodes, edges, constraints


def jaccard(a, b):
    union = len(a | b)
    return len(a & b) / union if union else 1.0


def weighted_jaccard(a, b):
    an, ae, ac = a
    bn, be, bc = b

    node_score = jaccard(an, bn)
    edge_score = jaccard(ae, be)

    if not ac and not bc:
        return (0.5 * node_score + 0.3 * edge_score) / 0.8

    constraint_score = jaccard(ac, bc)
    return (
        0.5 * node_score
        + 0.3 * edge_score
        + 0.2 * constraint_score
    )



print("Loading SchemaStore schemas...")

schemas = []

for path in sorted(SCHEMA_DIR.glob("*.json")):
    try:
        with path.open("r", encoding="utf-8") as f:
            schema = json.load(f)
        schemas.append((path.name, schema))
    except Exception as exc:
        print(f"Skipped {path.name}: {exc}")

print(f"Loaded {len(schemas)} schemas.")

if len(schemas) < 2:
    raise RuntimeError("Not enough schemas were loaded.")


print("Generating features and fingerprints...")

minhash = MinHash(num_perm=128)
simhash = SimHash(bit_length=128)

prepared = []

for name, schema in schemas:
    tokens = tokenize(schema)

    prepared.append({
        "name": name,
        "features": extract_features(schema),
        "minhash": minhash.generate(tokens),
        "simhash": simhash.generate(tokens)
    })


print("Calculating LSH candidates...")

lsh = LSH(b=16, r=8)

for item in prepared:
    lsh.insert(item["name"], item["minhash"])

candidates = lsh.get_candidate_pairs()

total_pairs = len(prepared) * (len(prepared) - 1) // 2
avoided = total_pairs - len(candidates)

print("Comparing all unique pairs...")

rankings = {
    "Weighted Jaccard": [],
    "MinHash-128": [],
    "SimHash-128": []
}

start_time = time.time()
count = 0

for a, b in combinations(prepared, 2):
    scores = {
        "Weighted Jaccard": weighted_jaccard(
            a["features"], b["features"]
        ),
        "MinHash-128": minhash.compare(
            a["minhash"], b["minhash"]
        ),
        "SimHash-128": simhash.compare(
            a["simhash"], b["simhash"]
        )
    }

    for algorithm, score in scores.items():
        rankings[algorithm].append({
            "schema_a": a["name"],
            "schema_b": b["name"],
            "score": round(score * 100, 4)
        })

    count += 1

    if count % 50000 == 0:
        print(f"Compared {count:,} / {total_pairs:,} pairs")

for algorithm in rankings:
    rankings[algorithm].sort(
        key=lambda item: item["score"], reverse=True
    )

print(f"Comparison completed in {time.time() - start_time:.2f} seconds.")


for algorithm, results in rankings.items():
    filename = algorithm.lower().replace(" ", "-")

    for limit in (20, 1000):
        output_file = OUT / f"{filename}-top{limit}.csv"

        with output_file.open(
            "w", newline="", encoding="utf-8-sig"
        ) as f:
            writer = csv.DictWriter(
                f,
                fieldnames=["rank", "schema_a", "schema_b", "score"]
            )
            writer.writeheader()

            for rank, result in enumerate(results[:limit], 1):
                writer.writerow({"rank": rank, **result})


review_pairs = {}

score_columns = {
    "Weighted Jaccard": "weighted_jaccard_score",
    "MinHash-128": "minhash_score",
    "SimHash-128": "simhash_score"
}

for algorithm, results in rankings.items():
    for result in results[:20]:
        pair = tuple(sorted((
            result["schema_a"],
            result["schema_b"]
        )))

        if pair not in review_pairs:
            review_pairs[pair] = {
                "schema_a": pair[0],
                "schema_b": pair[1],
                "weighted_jaccard_score": "",
                "minhash_score": "",
                "simhash_score": "",
                "reviewer_1": "",
                "reviewer_1_decision": "",
                "reviewer_1_notes": "",
                "reviewer_2": "",
                "reviewer_2_decision": "",
                "reviewer_2_notes": ""
            }

        review_pairs[pair][score_columns[algorithm]] = result["score"]

review_file = OUT / "manual-review.csv"

fields = [
    "schema_a", "schema_b",
    "weighted_jaccard_score", "minhash_score", "simhash_score",
    "reviewer_1", "reviewer_1_decision", "reviewer_1_notes",
    "reviewer_2", "reviewer_2_decision", "reviewer_2_notes"
]

with review_file.open(
    "w", newline="", encoding="utf-8-sig"
) as f:
    writer = csv.DictWriter(f, fieldnames=fields)
    writer.writeheader()
    writer.writerows(review_pairs.values())


summary = {
    "dataset": "SchemaStore",
    "schema_count": len(prepared),
    "total_unique_pairs": total_pairs,
    "algorithms": list(rankings.keys()),
    "top_pairs_per_algorithm": 20,
    "unique_manual_review_pairs": len(review_pairs),
    "reviewers": 2,
    "lsh": {
        "bands": 16,
        "rows_per_band": 8,
        "candidate_pairs": len(candidates),
        "comparisons_avoided": avoided,
        "reduction_percent": round(
            avoided / total_pairs * 100, 2
        )
    },
    "manual_review_completed": False,
    "note": (
        "SchemaStore pairs are unlabelled. "
        "Manual review is required before calculating precision."
    )
}

with (OUT / "schemastore-evaluation-summary.json").open(
    "w", encoding="utf-8"
) as f:
    json.dump(summary, f, indent=2)


print("\n========== SCHEMASTORE EVALUATION COMPLETE ==========")
print("Schemas:", len(prepared))
print("Total unique pairs:", f"{total_pairs:,}")
print("LSH candidates:", f"{len(candidates):,}")
print("Comparisons avoided:", f"{avoided:,}")
print("LSH reduction:", summary["lsh"]["reduction_percent"], "%")
print("Unique pairs for manual review:", len(review_pairs))
print("Output folder:", OUT)

for algorithm, results in rankings.items():
    print(
        f"{algorithm} top score:",
        results[0]["score"] if results else "N/A"
    )
