
import json
from pathlib import Path
from datetime import datetime

base = Path("Graph Representation and Structural Features")
features_folder = base / "Outputs" / "Features" / "NodeFeatures"
output_folder = base / "Experiments"
output_folder.mkdir(parents=True, exist_ok=True)

schema_pairs = [
    ("person-a", "person-property-order"),
    ("person-a", "person-identical-copy"),
    ("person-a", "person-age-minimum-18"),
    ("nested-profile-a", "nested-profile-b"),
    ("address-inline", "address-ref"),
    ("person-a", "person-email-added"),
    ("person-a", "person-fullname-renamed"),
    ("person-a", "person-age-number"),
    ("person-a", "person-age-removed"),
]


def load_nodes(schema_name):
    file_path = features_folder / f"{schema_name}_node_features.json"

    if not file_path.exists():
        raise FileNotFoundError(f"File not found: {file_path}")

    with open(file_path, "r", encoding="utf-8-sig") as file:
        data = json.load(file)

    return data["node_features"]


def jaccard_similarity(features_a, features_b):
    set_a = set(features_a)
    set_b = set(features_b)
    union = set_a | set_b

    if not union:
        return 1.0

    return len(set_a & set_b) / len(union)


def compare_nodes(nodes_a, nodes_b):
    candidates = []

    for index_a, node_a in enumerate(nodes_a):
        for index_b, node_b in enumerate(nodes_b):
            score = jaccard_similarity(
                node_a["features"],
                node_b["features"]
            )
            candidates.append((score, index_a, index_b))

    candidates.sort(reverse=True)

    used_a = set()
    used_b = set()
    matches = []

    for score, index_a, index_b in candidates:
        if index_a in used_a or index_b in used_b:
            continue

        used_a.add(index_a)
        used_b.add(index_b)

        features_a = set(nodes_a[index_a]["features"])
        features_b = set(nodes_b[index_b]["features"])

        matches.append({
            "node_a": nodes_a[index_a],
            "node_b": nodes_b[index_b],
            "similarity": score,
            "shared": features_a & features_b,
            "only_a": features_a - features_b,
            "only_b": features_b - features_a
        })

    unmatched_a = [
        node for i, node in enumerate(nodes_a)
        if i not in used_a
    ]

    unmatched_b = [
        node for i, node in enumerate(nodes_b)
        if i not in used_b
    ]

    denominator = max(len(nodes_a), len(nodes_b))

    overall_similarity = (
        sum(match["similarity"] for match in matches) / denominator
        if denominator else 1.0
    )

    return matches, unmatched_a, unmatched_b, overall_similarity


def format_features(features):
    if not features:
        return "- None"

    return "\n".join(
        f"- `{feature}`" for feature in sorted(features)
    )


def create_report(schema_a, schema_b):
    nodes_a = load_nodes(schema_a)
    nodes_b = load_nodes(schema_b)

    matches, unmatched_a, unmatched_b, node_similarity = compare_nodes(
        nodes_a, nodes_b
    )

    # Collect all unique features across the entire schema.
    all_features_a = set()
    all_features_b = set()

    for node in nodes_a:
        all_features_a.update(node["features"])

    for node in nodes_b:
        all_features_b.update(node["features"])

    shared_features = all_features_a & all_features_b
    only_a = all_features_a - all_features_b
    only_b = all_features_b - all_features_a
    union_features = all_features_a | all_features_b

    feature_similarity = (
        len(shared_features) / len(union_features)
        if union_features else 1.0
    )

    report = []

    report.append("# Node-Level Schema Feature Comparison")
    report.append("")

    report.append("## Schemas Compared")
    report.append(f"- Schema A: `{schema_a}`")
    report.append(f"- Schema B: `{schema_b}`")
    report.append("")

    report.append("## Node-Level Comparison Summary")
    report.append("")
    report.append("| Metric | Result |")
    report.append("|---|---:|")
    report.append(f"| Nodes in A | {len(nodes_a)} |")
    report.append(f"| Nodes in B | {len(nodes_b)} |")
    report.append(f"| Matched node pairs | {len(matches)} |")
    report.append(f"| Unmatched nodes in A | {len(unmatched_a)} |")
    report.append(f"| Unmatched nodes in B | {len(unmatched_b)} |")
    report.append(
        f"| Node-level similarity | {node_similarity * 100:.2f}% |"
    )
    report.append("")

    report.append("## Matched Node Details")
    report.append("")

    for number, match in enumerate(matches, start=1):
        a = match["node_a"]
        b = match["node_b"]

        report.append(f"### Match {number}")
        report.append("")
        report.append(
            f"- Schema A node: `{a['node_id']}` ({a['node_type']})"
        )
        report.append(
            f"- Schema B node: `{b['node_id']}` ({b['node_type']})"
        )
        report.append(
            f"- Similarity: **{match['similarity'] * 100:.2f}%**"
        )
        report.append("")

        report.append("**Shared Features**")
        report.append("")
        report.append(format_features(match["shared"]))
        report.append("")

        report.append("**Features Only in Schema A Node**")
        report.append("")
        report.append(format_features(match["only_a"]))
        report.append("")

        report.append("**Features Only in Schema B Node**")
        report.append("")
        report.append(format_features(match["only_b"]))
        report.append("")

    report.append("## Unmatched Nodes in Schema A")
    report.append("")

    if unmatched_a:
        for node in unmatched_a:
            report.append(
                f"- Node `{node['node_id']}` ({node['node_type']})"
            )
            report.append("")
            report.append(format_features(node["features"]))
            report.append("")
    else:
        report.append("- None")
        report.append("")

    report.append("## Unmatched Nodes in Schema B")
    report.append("")

    if unmatched_b:
        for node in unmatched_b:
            report.append(
                f"- Node `{node['node_id']}` ({node['node_type']})"
            )
            report.append("")
            report.append(format_features(node["features"]))
            report.append("")
    else:
        report.append("- None")
        report.append("")

    report.append("## Overall Feature Comparison")
    report.append("")
    report.append("| Metric | Result |")
    report.append("|---|---:|")
    report.append(f"| Unique features in A | {len(all_features_a)} |")
    report.append(f"| Unique features in B | {len(all_features_b)} |")
    report.append(f"| Shared features | {len(shared_features)} |")
    report.append(f"| Total unique features (union) | {len(union_features)} |")
    report.append(f"| Feature Jaccard similarity | {feature_similarity:.4f} |")
    report.append(
        f"| Feature similarity percentage | {feature_similarity * 100:.2f}% |"
    )
    report.append("")

    report.append("## Shared Features Across Both Schemas")
    report.append("")
    report.append(format_features(shared_features))
    report.append("")

    report.append("## Features Only in Schema A")
    report.append("")
    report.append(format_features(only_a))
    report.append("")

    report.append("## Features Only in Schema B")
    report.append("")
    report.append(format_features(only_b))
    report.append("")

    report.append("## Formulas")
    report.append("")
    report.append(
        "Node-level similarity = Sum of matched node similarities "
        "/ Maximum number of nodes"
    )
    report.append("")
    report.append(
        "Feature Jaccard similarity = Intersection / Union"
    )
    report.append("")
    report.append(
        f"J(A, B) = {len(shared_features)} / "
        f"{len(union_features)} = {feature_similarity:.4f}"
    )
    report.append("")

    report.append("## Result Interpretation")
    report.append("")
    report.append(
        f"The node-level comparison produced a similarity of "
        f"{node_similarity * 100:.2f}%."
    )
    report.append(
        f"The aggregated feature comparison produced a similarity of "
        f"{feature_similarity * 100:.2f}%."
    )
    report.append(
        "The node-level score considers one-to-one node matching and "
        "penalizes unmatched nodes. The aggregated feature score compares "
        "the unique feature sets across both complete schemas."
    )
    report.append("")
    report.append("## Methodology and Limitation")
    report.append("")
    report.append(
        "Node pairs are compared using Jaccard similarity over their "
        "extracted feature sets. A greedy one-to-one matching strategy "
        "assigns the highest-scoring available pairs."
    )
    report.append(
        "Greedy matching is an initial heuristic and does not guarantee "
        "the globally optimal assignment. Node IDs are used for reporting, "
        "not as matching features."
    )
    report.append("")
    report.append(
        "The aggregated feature score is a separate metric. It does not "
        "preserve which node contributed each feature."
    )
    report.append("")
    report.append(
        "////////////////////////////////////////////////////////////"
    )
    report.append(
        "/////////////// NODE COMPARISON COMPLETED //////////////////"
    )
    report.append(
        "////////////////////////////////////////////////////////////"
    )

    report_file = (
        output_folder /
        f"{schema_a}_vs_{schema_b}_node_comparison.md"
    )

    report_file.write_text("\n".join(report), encoding="utf-8")

    print(f"\n{schema_a} vs {schema_b}")
    print(f"Node-level similarity: {node_similarity * 100:.2f}%")
    print(f"Aggregated feature similarity: {feature_similarity * 100:.2f}%")
    print(f"Report saved: {report_file}")


for schema_a, schema_b in schema_pairs:
    create_report(schema_a, schema_b)

print("\nALL NODE-LEVEL COMPARISONS COMPLETED")
