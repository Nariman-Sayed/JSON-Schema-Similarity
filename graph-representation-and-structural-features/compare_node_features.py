import json
from pathlib import Path
from datetime import datetime

PROJECT_ROOT = Path(r"C:\Users\admin\Downloads\blaze-main\blaze-main")
BASE = PROJECT_ROOT / "Graph Representation and Structural Features"

FEATURES_FOLDER = BASE / "Outputs" / "Features" / "NodeFeatures"
OUTPUT_FOLDER = BASE / "Experiments" / "node_v2"
OUTPUT_FOLDER.mkdir(parents=True, exist_ok=True)

SCHEMA_PAIRS = [
    ("person-a", "person-property-order"),
    ("person-a", "person-identical-copy"),
    ("person-a", "person-age-minimum-18"),
    ("nested-profile-a", "nested-profile-b"),
    ("address-inline", "address-ref"),
    ("person-a", "person-email-added"),
    ("person-a", "person-fullname-renamed"),
    ("person-a", "person-age-number"),
    ("person-a", "person-age-removed"),
    ("oneof", "oneof-b"),
    ("anyof", "anyof-b"),
    ("allof", "allof-b"),
     ("items", "items-b"),

]


def load_nodes(schema_name):
    file_path = FEATURES_FOLDER / f"{schema_name}-updated-v2-graph-node-features.json"
    if not file_path.exists():
        raise FileNotFoundError(f"Node feature file not found: {file_path}")

    with file_path.open("r", encoding="utf-8-sig") as file:
        data = json.load(file)

    if "node_features" not in data:
        raise KeyError(f"'node_features' is missing from: {file_path}")

    return data["node_features"]


def get_feature_counts(node):
    """Use occurrence counts when available; otherwise treat each feature as count 1."""
    counts = node.get("feature_counts")
    if isinstance(counts, dict):
        return {
            str(feature): max(0, int(count))
            for feature, count in counts.items()
            if int(count) > 0
        }
    return {str(feature): 1 for feature in node.get("features", [])}


def count_jaccard_similarity(node_a, node_b):
    """Count-based Jaccard: sum(min counts) / sum(max counts)."""
    counts_a = get_feature_counts(node_a)
    counts_b = get_feature_counts(node_b)
    all_features = set(counts_a) | set(counts_b)

    if not all_features:
        return 1.0

    shared = sum(
        min(counts_a.get(feature, 0), counts_b.get(feature, 0))
        for feature in all_features
    )
    union = sum(
        max(counts_a.get(feature, 0), counts_b.get(feature, 0))
        for feature in all_features
    )
    return shared / union if union else 1.0


def compare_nodes(nodes_a, nodes_b):
    """Greedy one-to-one matching; zero-similarity pairs remain unmatched."""
    candidates = []

    for index_a, node_a in enumerate(nodes_a):
        for index_b, node_b in enumerate(nodes_b):
            score = count_jaccard_similarity(node_a, node_b)
            if score > 0:
                candidates.append((score, index_a, index_b))

    candidates.sort(key=lambda item: item[0], reverse=True)

    used_a, used_b, matches = set(), set(), []

    for score, index_a, index_b in candidates:
        if index_a in used_a or index_b in used_b:
            continue
        used_a.add(index_a)
        used_b.add(index_b)
        matches.append({
            "node_a": nodes_a[index_a],
            "node_b": nodes_b[index_b],
            "similarity": score,
        })

    unmatched_a = [
        node for i, node in enumerate(nodes_a) if i not in used_a
    ]
    unmatched_b = [
        node for i, node in enumerate(nodes_b) if i not in used_b
    ]

    denominator = max(len(nodes_a), len(nodes_b))
    overall = (
        sum(match["similarity"] for match in matches) / denominator
        if denominator else 1.0
    )
    return matches, unmatched_a, unmatched_b, overall


def feature_differences(node_a, node_b):
    counts_a = get_feature_counts(node_a)
    counts_b = get_feature_counts(node_b)

    shared, higher_a, higher_b = [], [], []

    for feature in sorted(set(counts_a) | set(counts_b)):
        count_a = counts_a.get(feature, 0)
        count_b = counts_b.get(feature, 0)

        if count_a > 0 and count_b > 0:
            shared.append({
                "feature": feature,
                "count_a": count_a,
                "count_b": count_b,
            })
        if count_a > count_b:
            higher_a.append({
                "feature": feature,
                "count_a": count_a,
                "count_b": count_b,
            })
        if count_b > count_a:
            higher_b.append({
                "feature": feature,
                "count_a": count_a,
                "count_b": count_b,
            })

    return shared, higher_a, higher_b


def create_report(schema_a, schema_b):
    nodes_a = load_nodes(schema_a)
    nodes_b = load_nodes(schema_b)
    matches, unmatched_a, unmatched_b, overall = compare_nodes(nodes_a, nodes_b)

    report = [
        "# Node-Level Schema Comparison",
        "",
        f"**Schema A:** {schema_a}",
        f"**Schema B:** {schema_b}",
        f"**Date:** {datetime.now().strftime('%Y-%m-%d %H:%M')}",
        "",
        "## Comparison method",
        "",
        "- Compares the complete node-level feature set.",
        "- Uses feature occurrence counts from `feature_counts`.",
        "- Calculates count-based Jaccard similarity for every node pair.",
        "- Uses greedy one-to-one matching, highest similarity first.",
        "- Zero-similarity pairs are left unmatched.",
        "- Unmatched nodes contribute zero to the overall similarity.",
        "",
        "## Comparison Summary",
        "",
        "| Metric | Result |",
        "|---|---:|",
        f"| Nodes in A | {len(nodes_a)} |",
        f"| Nodes in B | {len(nodes_b)} |",
        f"| Matched node pairs | {len(matches)} |",
        f"| Unmatched nodes in A | {len(unmatched_a)} |",
        f"| Unmatched nodes in B | {len(unmatched_b)} |",
        f"| Node-level similarity | {overall:.4f} |",
        f"| Node-level similarity percentage | {overall * 100:.2f}% |",
        "",
        "## Matched Nodes",
        "",
        "| Node A | Type A | Node B | Type B | Similarity |",
        "|---|---|---|---|---:|",
    ]

    for match in matches:
        a, b = match["node_a"], match["node_b"]
        report.append(
            f"| {a['node_id']} | {a['node_type']} | "
            f"{b['node_id']} | {b['node_type']} | "
            f"{match['similarity'] * 100:.2f}% |"
        )

    report.extend(["", "## Matched Node Feature Details", ""])

    for number, match in enumerate(matches, start=1):
        a, b = match["node_a"], match["node_b"]
        shared, higher_a, higher_b = feature_differences(a, b)

        report.extend([
            f"### Match {number}: A:{a['node_id']} ({a['node_type']}) "
            f"vs B:{b['node_id']} ({b['node_type']})",
            f"**Similarity:** {match['similarity'] * 100:.2f}%",
            "",
            "**Shared features**",
        ])
        if shared:
            for item in shared:
                report.append(
                    f"- `{item['feature']}` "
                    f"(A count: {item['count_a']}, B count: {item['count_b']})"
                )
        else:
            report.append("- None")

        report.extend(["", "**Features with a higher count in A or only in A**"])
        if higher_a:
            for item in higher_a:
                report.append(
                    f"- `{item['feature']}` "
                    f"(A count: {item['count_a']}, B count: {item['count_b']})"
                )
        else:
            report.append("- None")

        report.extend(["", "**Features with a higher count in B or only in B**"])
        if higher_b:
            for item in higher_b:
                report.append(
                    f"- `{item['feature']}` "
                    f"(A count: {item['count_a']}, B count: {item['count_b']})"
                )
        else:
            report.append("- None")
        report.append("")

    report.extend(["## Unmatched Nodes in A", ""])
    if unmatched_a:
        for node in unmatched_a:
            report.append(f"- Node {node['node_id']} ({node['node_type']})")
    else:
        report.append("- None")

    report.extend(["", "## Unmatched Nodes in B", ""])
    if unmatched_b:
        for node in unmatched_b:
            report.append(f"- Node {node['node_id']} ({node['node_type']})")
    else:
        report.append("- None")
    report.append("")

    md_file = OUTPUT_FOLDER / f"{schema_a}_vs_{schema_b}_node_comparison.md"
    md_file.write_text("\n".join(report), encoding="utf-8")

    print(f"\n{schema_a} vs {schema_b}")
    print(f"Nodes A: {len(nodes_a)}")
    print(f"Nodes B: {len(nodes_b)}")
    print(f"Matched pairs: {len(matches)}")
    print(f"Node-level similarity: {overall * 100:.2f}%")
    print(f"Markdown report: {md_file}")


def main():
    print(f"Node feature input folder: {FEATURES_FOLDER}")
    print(f"Experiment output folder: {OUTPUT_FOLDER}")

    if not FEATURES_FOLDER.exists():
        raise FileNotFoundError(
            f"Node feature folder not found: {FEATURES_FOLDER}"
        )

    for schema_a, schema_b in SCHEMA_PAIRS:
        create_report(schema_a, schema_b)

    print("\nALL NODE-LEVEL COMPARISONS COMPLETED")


if __name__ == "__main__":
    main()
