
import csv
import json
import time
import importlib.util
from pathlib import Path
from itertools import combinations

REPO = Path(r"D:\grad\JSON-Schema-Similarity")
SCHEMA_DIR = Path(r"D:\grad\schemastore\src\schemas\json")

PROTOTYPE = (
    REPO
    / "docs/research/fingerprint-candidates/prototype_fingerprinters.py"
)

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

    constraint_keys = {
        "minLength", "maxLength",
        "minimum", "maximum",
        "exclusiveMinimum", "exclusiveMaximum",
        "multipleOf",
        "minItems", "maxItems", "uniqueItems",
        "minProperties", "maxProperties",
        "minContains", "maxContains",
        "pattern", "format",
        "enum", "const",
        "$ref", "$dynamicRef",
        "contentEncoding", "contentMediaType"
    }

    ignored_annotations = {
        "$schema", "$id", "$anchor", "$dynamicAnchor",
        "title", "description", "$comment",
        "examples", "default", "deprecated",
        "readOnly", "writeOnly"
    }

    named_schema_keys = {
        "properties",
        "patternProperties",
        "$defs",
        "definitions",
        "dependentSchemas"
    }

    single_schema_keys = {
        "items",
        "additionalItems",
        "additionalProperties",
        "unevaluatedProperties",
        "unevaluatedItems",
        "contains",
        "propertyNames",
        "not",
        "if",
        "then",
        "else",
        "contentSchema"
    }

    multiple_schema_keys = {
        "allOf",
        "anyOf",
        "oneOf",
        "prefixItems"
    }

    def add_constraint(path, key, value):
        if key == "enum" and isinstance(value, list):
            value = sorted(
                value,
                key=lambda x: json.dumps(
                    x,
                    sort_keys=True,
                    ensure_ascii=False
                )
            )

        serialized = json.dumps(
            value,
            sort_keys=True,
            separators=(",", ":"),
            ensure_ascii=False
        )

        constraints.add(
            f"constraint:{path}:{key}:{serialized}"
        )

    def visit(current, path="$", parent_type=None):

        if isinstance(current, bool):
            typ = f"boolean-schema:{current}"

            nodes.add(f"node:{path}:{typ}")

            if parent_type is not None:
                edges.add(
                    f"edge:{parent_type}->{path}:{typ}"
                )

            return

        if not isinstance(current, dict):
            return

        typ = current.get("type", "any")

        if isinstance(typ, list):
            typ = "|".join(sorted(str(t) for t in typ))

        nodes.add(f"node:{path}:{typ}")

        if parent_type is not None:
            edges.add(f"edge:{parent_type}->{path}:{typ}")

        for key in constraint_keys:
            if key in current:
                add_constraint(path, key, current[key])

        if isinstance(current.get("required"), list):
            for name in sorted(current["required"]):
                constraints.add(
                    f"required:{path}:{name}"
                )

        if isinstance(current.get("dependentRequired"), dict):
            for name, required in sorted(
                current["dependentRequired"].items()
            ):
                if isinstance(required, list):
                    for dependency in sorted(required):
                        constraints.add(
                            f"dependent-required:{path}:"
                            f"{name}:{dependency}"
                        )

        for key in named_schema_keys:
            value = current.get(key)

            if isinstance(value, dict):
                for name, child in sorted(value.items()):
                    child_path = f"{path}.{key}[{name}]"

                    nodes.add(
                        f"schema-keyword:{child_path}"
                    )

                    edges.add(
                        f"schema-edge:{path}->{child_path}"
                    )

                    visit(child, child_path, typ)

        for key in single_schema_keys:
            if key in current:
                
                child = current[key]

                if key == "items" and isinstance(child, list):
                    continue

                child_path = f"{path}.{key}"

                nodes.add(
                    f"schema-keyword:{child_path}"
                )

                edges.add(
                    f"schema-edge:{path}->{child_path}"
                )

                visit(child, child_path, typ)

        for key in multiple_schema_keys:
            value = current.get(key)

            if isinstance(value, list):
                children = list(value)

                if key in ("allOf", "anyOf", "oneOf"):
                    children.sort(
                        key=lambda child: json.dumps(
                            child,
                            sort_keys=True,
                            ensure_ascii=False
                        )
                    )

                for index, child in enumerate(children):
                    child_path = f"{path}.{key}[{index}]"

                    nodes.add(
                        f"schema-keyword:{child_path}"
                    )

                    edges.add(
                        f"schema-edge:{path}->{child_path}"
                    )

                    visit(child, child_path, typ)

        if isinstance(current.get("items"), list):
            for index, child in enumerate(current["items"]):
                child_path = f"{path}.items[{index}]"

                nodes.add(
                    f"schema-keyword:{child_path}"
                )

                edges.add(
                    f"schema-edge:{path}->{child_path}"
                )

                visit(child, child_path, typ)

        dependencies = current.get("dependencies")

        if isinstance(dependencies, dict):
            for name, dependency in sorted(dependencies.items()):
                child_path = f"{path}.dependencies[{name}]"

                if isinstance(dependency, dict) or isinstance(
                    dependency, bool
                ):
                    nodes.add(
                        f"schema-keyword:{child_path}"
                    )

                    edges.add(
                        f"schema-edge:{path}->{child_path}"
                    )

                    visit(dependency, child_path, typ)

                elif isinstance(dependency, list):
                    for required_name in sorted(dependency):
                        constraints.add(
                            f"dependency:{path}:{name}:{required_name}"
                        )

        handled = (
            constraint_keys
            | ignored_annotations
            | named_schema_keys
            | single_schema_keys
            | multiple_schema_keys
            | {
                "required",
                "dependentRequired",
                "dependencies",
                "type"
            }
        )

        for key, value in current.items():
            if key in handled:
                continue

            if (
                isinstance(value, (str, int, float, bool))
                or value is None
            ):
                add_constraint(path, key, value)

    visit(schema)

    return nodes, edges, constraints


def jaccard(a, b):
    union = len(a | b)

    if union == 0:
        return 1.0

    return len(a & b) / union


def weighted_jaccard(a, b):
    an, ae, ac = a
    bn, be, bc = b

    categories = [
        (an, bn, 0.5),
        (ae, be, 0.3),
        (ac, bc, 0.2)
    ]

    weighted_score = 0.0
    active_weight = 0.0

    for left, right, weight in categories:

        if not left and not right:
            continue

        weighted_score += weight * jaccard(left, right)
        active_weight += weight

    if active_weight == 0:
        return 0.0

    return weighted_score / active_weight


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


print("\nGenerating features and fingerprints...")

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

print(f"Prepared {len(prepared)} schemas.")

print("\nCalculating LSH candidates...")

lsh = LSH(b=16, r=8)

for item in prepared:
    lsh.insert(item["name"], item["minhash"])

candidates = lsh.get_candidate_pairs()

total_pairs = (
    len(prepared) * (len(prepared) - 1) // 2
)

avoided = total_pairs - len(candidates)

reduction = (
    avoided / total_pairs * 100
    if total_pairs
    else 0
)

print("LSH candidate generation completed.")


print("\nComparing all unique pairs...")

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
            a["features"],
            b["features"]
        ),

        "MinHash-128": minhash.compare(
            a["minhash"],
            b["minhash"]
        ),

        "SimHash-128": simhash.compare(
            a["simhash"],
            b["simhash"]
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
        print(
            f"Compared {count:,} / {total_pairs:,} pairs"
        )

for algorithm in rankings:
    rankings[algorithm].sort(
        key=lambda item: item["score"],
        reverse=True
    )

elapsed = time.time() - start_time

print(
    f"Comparison completed in {elapsed:.2f} seconds."
)


print("\nExporting ranking CSV files...")

for algorithm, results in rankings.items():

    filename = algorithm.lower().replace(" ", "-")

    for limit in (20, 1000):

        output_file = OUT / f"{filename}-top{limit}.csv"

        with output_file.open(
            "w",
            newline="",
            encoding="utf-8-sig"
        ) as f:

            writer = csv.DictWriter(
                f,
                fieldnames=[
                    "rank",
                    "schema_a",
                    "schema_b",
                    "score"
                ]
            )

            writer.writeheader()

            for rank, result in enumerate(
                results[:limit], 1
            ):
                writer.writerow({
                    "rank": rank,
                    **result
                })


print("\nPreparing manual-review CSV...")

score_columns = {
    "Weighted Jaccard": "weighted_jaccard_score",
    "MinHash-128": "minhash_score",
    "SimHash-128": "simhash_score"
}

pair_scores = {}

for algorithm, results in rankings.items():

    pair_scores[algorithm] = {}

    for result in results:

        pair = tuple(sorted((
            result["schema_a"],
            result["schema_b"]
        )))

        pair_scores[algorithm][pair] = result["score"]


review_pairs = {}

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


# Populate all three scores for every selected pair.
for pair, row in review_pairs.items():

    for algorithm, column in score_columns.items():

        row[column] = pair_scores[algorithm].get(
            pair, ""
        )


review_file = OUT / "manual-review.csv"

fields = [
    "schema_a",
    "schema_b",

    "weighted_jaccard_score",
    "minhash_score",
    "simhash_score",

    "reviewer_1",
    "reviewer_1_decision",
    "reviewer_1_notes",

    "reviewer_2",
    "reviewer_2_decision",
    "reviewer_2_notes"
]

with review_file.open(
    "w",
    newline="",
    encoding="utf-8-sig"
) as f:

    writer = csv.DictWriter(
        f,
        fieldnames=fields
    )

    writer.writeheader()
    writer.writerows(review_pairs.values())


summary = {
    "dataset": "SchemaStore",
    "schema_count": len(prepared),
    "total_unique_pairs": total_pairs,

    "algorithms": list(rankings.keys()),

    "weighted_jaccard": {
        "feature_extraction": (
            "Extended syntactic extraction including "
            "patternProperties, schema combinators, "
            "additionalProperties and other schema keywords."
        ),
        "weights": {
            "nodes": 0.5,
            "edges": 0.3,
            "constraints": 0.2
        }
    },

    "minhash_and_simhash": {
        "tokenizer": (
            "Original teammate tokenize_schema_syntactic "
            "implementation, unchanged."
        ),
        "note": (
            "Its supported schema keywords are limited. "
            "For example, patternProperties is not traversed "
            "by the current implementation."
        )
    },

    "top_pairs_per_algorithm": 20,
    "unique_manual_review_pairs": len(review_pairs),
    "reviewers": 2,

    "lsh": {
        "bands": 16,
        "rows_per_band": 8,
        "candidate_pairs": len(candidates),
        "comparisons_avoided": avoided,
        "reduction_percent": round(reduction, 2),
        "recall_measured": False,
        "note": (
            "Comparison reduction measures computational "
            "savings only. SchemaStore has no exhaustive "
            "ground-truth labels, so candidate recall "
            "cannot be established from this experiment."
        )
    },

    "manual_review_completed": False,

    "note": (
        "SchemaStore pairs are unlabelled. The manual-review "
        "CSV contains the union of each algorithm's top 20 "
        "pairs and all three scores for each selected pair. "
        "Two independent reviewers are required before "
        "calculating Precision@20."
    )
}

summary_file = OUT / "schemastore-evaluation-summary.json"

with summary_file.open(
    "w",
    encoding="utf-8"
) as f:

    json.dump(summary, f, indent=2)


print("\n========== SCHEMASTORE EVALUATION COMPLETE ==========")

print("Schemas:", len(prepared))
print("Total unique pairs:", f"{total_pairs:,}")

print("LSH candidates:", f"{len(candidates):,}")
print("Comparisons avoided:", f"{avoided:,}")
print("LSH reduction:", f"{reduction:.2f}%")

print(
    "Unique pairs for manual review:",
    len(review_pairs)
)

print(
    "Comparison time:",
    f"{elapsed:.2f} seconds"
)

print("Output folder:", OUT)

print("\nTop scores:")

for algorithm, results in rankings.items():

    print(
        f"{algorithm}:",
        results[0]["score"] if results else "N/A"
    )

print("\nGenerated files:")

for file in sorted(OUT.glob("*")):
    if file.is_file():
        print(" -", file.name)

print("\n======================================================")
