import json
from pathlib import Path
from datetime import datetime

# Project folders
base = Path("Graph Representation and Structural Features")
features_folder = base / "Outputs" / "Features" / "TokenSets" / "ubdated_v2"
output_folder = base / "Experiments" / "v2"

output_folder.mkdir(parents=True, exist_ok=True)

# Schema names (without -features.json)
schema_a = "items-updated-v2-graph"
schema_b = "items-b-updated-v2-graph"

# Feature file paths
file_a = features_folder / f"{schema_a}-features.json"
file_b = features_folder / f"{schema_b}-features.json"

# Check files
for file in [file_a, file_b]:
    if not file.exists():
        raise FileNotFoundError(f"Feature file not found: {file}")

# Load feature data
with open(file_a, "r", encoding="utf-8-sig") as f:
    data_a = json.load(f)

with open(file_b, "r", encoding="utf-8-sig") as f:
    data_b = json.load(f)

# Load feature sets for ordinary Jaccard.
features_a = set(data_a["features"])
features_b = set(data_b["features"])

# Load feature counts for weighted Jaccard.

import re

def load_feature_counts(data):
    counts = {}

    for item in data.get("features", []):
        match = re.search(r" count=(\d+)$", item)

        if match:
            feature = item[:match.start()]
            count = int(match.group(1))
        else:
            feature = item
            count = 1

        counts[feature] = counts.get(feature, 0) + count

    return counts

    # Older output: each feature is treated as occurring once.
    counts = {}
    for feature in data.get("features", []):
        counts[str(feature)] = counts.get(str(feature), 0) + 1
    return counts


counts_a = load_feature_counts(data_a)
counts_b = load_feature_counts(data_b)

# Calculate ordinary Jaccard comparison.
shared = features_a & features_b
unique = features_a | features_b
only_a = features_a - features_b
only_b = features_b - features_a

similarity = len(shared) / len(unique) if unique else 1.0

# Calculate weighted Jaccard comparison.
all_counted_features = set(counts_a) | set(counts_b)

weighted_shared = sum(
    min(counts_a.get(feature, 0), counts_b.get(feature, 0))
    for feature in all_counted_features
)

weighted_total = sum(
    max(counts_a.get(feature, 0), counts_b.get(feature, 0))
    for feature in all_counted_features
)

weighted_similarity = (
    weighted_shared / weighted_total if weighted_total else 1.0
)

# Build Markdown report
lines = []

lines.append("# JSON Schema Feature Comparison")
lines.append("")
# lines.append(f"**Date:** {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
lines.append("")
lines.append("## Schemas Compared")
lines.append(f"- Schema A: `{schema_a}`")
lines.append(f"- Schema B: `{schema_b}`")
lines.append("")
lines.append("## Comparison Summary")
lines.append("")
lines.append("| Metric | Result |")
lines.append("|---|---:|")
lines.append(f"| Features in A | {len(features_a)} |")
lines.append(f"| Features in B | {len(features_b)} |")
lines.append(f"| Shared features (intersection) | {len(shared)} |")
lines.append(f"| Total unique features (union) | {len(unique)} |")
lines.append(f"| Jaccard similarity | {similarity:.4f} |")
lines.append(f"| Jaccard similarity percentage | {similarity * 100:.2f}% |")
lines.append(f"| Weighted shared count (sum of minimums) | {weighted_shared} |")
lines.append(f"| Weighted total count (sum of maximums) | {weighted_total} |")
lines.append(f"| Weighted Jaccard similarity | {weighted_similarity:.4f} |")
lines.append(f"| Weighted Jaccard percentage | {weighted_similarity * 100:.2f}% |")
lines.append("")

lines.append("## Shared Features")
lines.append("")
for item in sorted(shared):
    lines.append(f"- `{item}`")
lines.append("")

lines.append("## Features Only in Schema A")
lines.append("")
for item in sorted(only_a):
    lines.append(f"- `{item}`")
lines.append("")

lines.append("## Features Only in Schema B")
lines.append("")
for item in sorted(only_b):
    lines.append(f"- `{item}`")
lines.append("")

lines.append("## Features with Different Counts")
lines.append("")
different_counts = [
    feature for feature in sorted(all_counted_features)
    if counts_a.get(feature, 0) != counts_b.get(feature, 0)
]

if different_counts:
    lines.append("| Feature | Schema A count | Schema B count |")
    lines.append("|---|---:|---:|")
    for feature in different_counts:
        lines.append(
            f"| `{feature}` | {counts_a.get(feature, 0)} | "
            f"{counts_b.get(feature, 0)} |"
        )
else:
    lines.append("Both schemas have the same count for every feature.")
lines.append("")

lines.append("## Formulas")
lines.append("")
lines.append("**Ordinary Jaccard Similarity**")
lines.append("")
lines.append("J(A, B) = Intersection / Union")
lines.append("")
lines.append(
    f"J(A, B) = {len(shared)} / {len(unique)} = {similarity:.4f}"
)
lines.append("")
lines.append("**Weighted Jaccard Similarity**")
lines.append("")
lines.append("Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts")
lines.append("")
lines.append(
    f"Weighted J(A, B) = {weighted_shared} / {weighted_total} "
    f"= {weighted_similarity:.4f}"
)
lines.append("")
lines.append(
    "For each feature, the minimum of the two counts contributes to the "
    "shared amount, while the maximum contributes to the total amount."
)
lines.append("")

lines.append("## Result Interpretation")
lines.append("")
if similarity == 1.0:
    lines.append("Both schemas have identical feature sets.")
elif similarity == 0.0:
    lines.append("The schemas have no shared features.")
else:
    lines.append(
        f"The schemas share {similarity * 100:.2f}% "
        "of their combined unique features when feature presence is considered."
    )

lines.append("")
lines.append(
    f"Weighted Jaccard is {weighted_similarity * 100:.2f}%. "
    "It also considers how many times each feature occurs."
)
lines.append("")

lines.append("////////////////////////////////////////////////////////////")
lines.append("/////////////// COMPARISON COMPLETED ///////////////////////")
lines.append("////////////////////////////////////////////////////////////")

# Save Markdown report
output_folder = base / "Experiments" / "v2"
output_folder.mkdir(parents=True, exist_ok=True)

report_file = output_folder / f"{schema_a}_vs_{schema_b}_comparison.md"
with open(report_file, "w", encoding="utf-8") as f:
    f.write("\n".join(lines))

# Display results in terminal
print("\n".join(lines))
print(f"\nReport saved successfully: {report_file}")
