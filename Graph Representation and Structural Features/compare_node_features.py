
import json
from pathlib import Path
from datetime import datetime

base = Path("Graph Representation and Structural Features")

features_folder = base / "Outputs" / "Features" / "NodeFeatures"
output_folder = base / "Experiments"
output_folder.mkdir(parents=True, exist_ok=True)

# Use the same schema pairs as the whole-schema experiment.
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
    # Calculate similarity for every possible node pair.
    candidates = []

    for index_a, node_a in enumerate(nodes_a):
        for index_b, node_b in enumerate(nodes_b):
            score = jaccard_similarity(
                node_a["features"],
                node_b["features"]
            )

            candidates.append((score, index_a, index_b))

    # Sort from highest similarity to lowest.
    candidates.sort(reverse=True)

    # Greedy one-to-one matching.
    used_a = set()
    used_b = set()
    matches = []

    for score, index_a, index_b in candidates:
        if index_a in used_a or index_b in used_b:
            continue

        used_a.add(index_a)
        used_b.add(index_b)

        matches.append({
            "node_a": nodes_a[index_a],
            "node_b": nodes_b[index_b],
            "similarity": score
        })

    unmatched_a = [
        node for i, node in enumerate(nodes_a)
        if i not in used_a
    ]

    unmatched_b = [
        node for i, node in enumerate(nodes_b)
        if i not in used_b
    ]

    # Unmatched nodes count as zero similarity.
    denominator = max(len(nodes_a), len(nodes_b))

    overall_similarity = (
        sum(match["similarity"] for match in matches) / denominator
        if denominator else 1.0
    )

    return matches, unmatched_a, unmatched_b, overall_similarity


def create_report(schema_a, schema_b):
    nodes_a = load_nodes(schema_a)
    nodes_b = load_nodes(schema_b)

    matches, unmatched_a, unmatched_b, overall = compare_nodes(
        nodes_a, nodes_b
    )

    report = []

    report.append("# Node-Level Schema Comparison")
    report.append("")
    report.append(f"**Schema A:** {schema_a}")
    report.append(f"**Schema B:** {schema_b}")
    report.append(f"**Date:** {datetime.now().strftime('%Y-%m-%d %H:%M')}")
    report.append("")

    report.append("## Summary")
    report.append("")
    report.append(f"- Nodes in A: {len(nodes_a)}")
    report.append(f"- Nodes in B: {len(nodes_b)}")
    report.append(f"- Matched node pairs: {len(matches)}")
    report.append(f"- Unmatched nodes in A: {len(unmatched_a)}")
    report.append(f"- Unmatched nodes in B: {len(unmatched_b)}")
    report.append(f"- Node-level similarity: **{overall * 100:.2f}%**")
    report.append("")

    report.append("## Matched Nodes")
    report.append("")
    report.append("| Node A | Type A | Node B | Type B | Similarity |")
    report.append("|---|---|---|---|---:|")

    for match in matches:
        a = match["node_a"]
        b = match["node_b"]

        report.append(
            f"| {a['node_id']} | {a['node_type']} "
            f"| {b['node_id']} | {b['node_type']} "
            f"| {match['similarity'] * 100:.2f}% |"
        )

    report.append("")
    report.append("## Unmatched Nodes in A")
    report.append("")

    if unmatched_a:
        for node in unmatched_a:
            report.append(
                f"- Node {node['node_id']} ({node['node_type']})"
            )
    else:
        report.append("- None")

    report.append("")
    report.append("## Unmatched Nodes in B")
    report.append("")

    if unmatched_b:
        for node in unmatched_b:
            report.append(
                f"- Node {node['node_id']} ({node['node_type']})"
            )
    else:
        report.append("- None")

    report.append("")


   

    report_file = (
        output_folder /
        f"{schema_a}_vs_{schema_b}_node_comparison.md"
    )

    report_file.write_text("\n".join(report), encoding="utf-8")

    print(f"\n{schema_a} vs {schema_b}")
    print(f"Nodes A: {len(nodes_a)}")
    print(f"Nodes B: {len(nodes_b)}")
    print(f"Matched pairs: {len(matches)}")
    print(f"Node-level similarity: {overall * 100:.2f}%")
    print(f"Report: {report_file}")


for schema_a, schema_b in schema_pairs:
    create_report(schema_a, schema_b)

print("\nALL NODE-LEVEL COMPARISONS COMPLETED")
