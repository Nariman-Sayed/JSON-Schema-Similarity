
import json
from pathlib import Path
from datetime import datetime

# Project folders
base = Path("Graph Representation and Structural Features")
features_folder = base / "Outputs" / "Features" / "TokenSets"
output_folder = base / "Experiments"

output_folder.mkdir(parents=True, exist_ok=True)

# Schema names (without _features.json)
schema_a = "nested-profile-a"
schema_b = "nested-profile-b"

# Feature file paths
file_a = features_folder / f"{schema_a}_features.json"
file_b = features_folder / f"{schema_b}_features.json"

# Check files
for file in [file_a, file_b]:
    if not file.exists():
        raise FileNotFoundError(f"Feature file not found: {file}")

# Load features
with open(file_a, "r", encoding="utf-8-sig") as f:
    features_a = set(json.load(f)["features"])

with open(file_b, "r", encoding="utf-8-sig") as f:
    features_b = set(json.load(f)["features"])

# Calculate comparison
shared = features_a & features_b
unique = features_a | features_b
only_a = features_a - features_b
only_b = features_b - features_a

similarity = len(shared) / len(unique) if unique else 1.0

# Build Markdown report
lines = []

lines.append("# JSON Schema Feature Comparison")
lines.append("")
#lines.append(f"**Date:** {datetime.now().strftime('%Y-%m-%d %H:%M:%S')}")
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
lines.append(f"| Similarity percentage | {similarity * 100:.2f}% |")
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

lines.append("## Formula")
lines.append("")
lines.append("Jaccard Similarity = Intersection / Union")
lines.append("")
lines.append(
    f"J(A, B) = {len(shared)} / {len(unique)} = {similarity:.4f}"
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
        "of their combined unique features."
    )

lines.append("")
lines.append("////////////////////////////////////////////////////////////")
lines.append("/////////////// COMPARISON COMPLETED ///////////////////////")
lines.append("////////////////////////////////////////////////////////////")

# Save Markdown report
report_file = output_folder / f"{schema_a}_vs_{schema_b}_comparison.md"

with open(report_file, "w", encoding="utf-8") as f:
    f.write("\n".join(lines))

# Display results in terminal
print("\n".join(lines))
print(f"\nReport saved successfully: {report_file}")
