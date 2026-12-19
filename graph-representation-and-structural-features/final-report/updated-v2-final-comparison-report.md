# Updated V2 Final Comparison Report

## Purpose

This report summarizes the generated V2 full-feature and node-level JSON Schema comparison results. It uses the existing reports as sources and does not modify or recompute the underlying experiments.

The results cover:

- Whole-schema feature comparison, also called full-feature comparison.
- Count-based node-level comparison.
- Structural changes such as property renaming, property removal, type changes, constraints, and reference representation.

## Full-Feature V2 Results

| Schema comparison | Jaccard similarity |
|---|---:|
| `person-property-order` vs. `person-identical-copy` | 100.00% |
| `person-identical-copy` vs. `person-a` | 97.30% |
| `person-a` vs. `person-identical-copy` | 97.30% |
| `person-identical-copy` vs. `person-age-minimum-18` | 97.30% |
| `address-inline` vs. `address-ref` | 97.50% |
| `person-identical-copy` vs. `person-fullname-renamed` | 71.43% |
| `person-identical-copy` vs. `person-age-number` | 73.17% |
| `person-identical-copy` vs. `person-age-removed` | 72.22% |
| `person-identical-copy` vs. `person-email-added` | 68.09% |
| `allof` vs. `allof-b` | 83.12% |
| `anyof` vs. `anyof-b` | 81.97% |
| `items` vs. `items-b` | 81.82% |
| `oneof` vs. `oneof-b` | 81.97% |

## Node-Level V2 Results

| Schema comparison | Node-level similarity |
|---|---:|
| `person-property-order` vs. `person-a` | 93.33% |
| `person-identical-copy` vs. `person-a` | 93.33% |
| `person-age-minimum-18` vs. `person-a` | 90.00% |
| `nested-profile-a` vs. `nested-profile-b` | 97.96% |
| `address-inline` vs. `address-ref` | 98.57% |
| `person-email-added` vs. `person-a` | 73.75% |
| `person-fullname-renamed` vs. `person-a` | 84.76% |
| `person-age-number` vs. `person-a` | 75.20% |
| `person-age-removed` vs. `person-a` | 73.64% |
| `allof` vs. `allof-b` | 86.07% |
| `anyof` vs. `anyof-b` | 88.81% |
| `items` vs. `items-b` | 77.27% |
| `oneof` vs. `oneof-b` | 88.81% |

## Main Findings

### Property order

The full-feature comparison reports 100.00% similarity for the property-order experiment, showing that property order does not affect the measured feature set.

### Identical and near-identical schemas

The identical-copy and minimum-constraint comparisons remain highly similar in the full-feature reports, at approximately 97%.

The node-level method reports 93.33% for identical and property-order variants, and 90.00% for the minimum-constraint variant.

### Structural changes

Changing or removing properties generally reduces similarity:

- Renaming `name` to `fullName`: 71.43% full-feature; 84.76% node-level.
- Changing `age` from integer to number: 73.17% full-feature; 75.20% node-level.
- Removing `age`: 72.22% full-feature; 73.64% node-level.
- Adding `email`: 68.09% full-feature; 73.75% node-level.

### Inline and referenced address representations

The address inline-versus-reference comparison is:

- 97.50% with full-feature comparison.
- 98.57% with node-level comparison.

### Combined keywords

The combined-keyword scores differ between the methods:

- `allof`: 83.12% full-feature; 86.07% node-level.
- `anyof`: 81.97% full-feature; 88.81% node-level.
- `items`: 81.82% full-feature; 77.27% node-level.
- `oneof`: 81.97% full-feature; 88.81% node-level.

## Which Method Is Better?

### Recommended method: use both

Use the full-feature method as the **headline overall similarity score** and use the node-level method as the **structural explanation**.

| Need | Better method | Reason |
|---|---|---|
| One compact score for overall similarity | Full-feature | Compares the complete unique-feature inventory across each schema. |
| Explain which nodes changed | Node-level | Keeps feature ownership attached to graph nodes and reports matched and unmatched nodes. |
| Compare schemas consistently in an aggregate table | Full-feature | Provides a simple Jaccard percentage for a direct whole-schema comparison. |
| Investigate local property or constraint changes | Node-level | Shows individual node matches and local feature differences. |
| Establish actual JSON Schema semantic equivalence | Neither | Neither method validates accepted-instance behavior. |

### Final recommendation

The **full-feature V2 method is the better headline measure** for “How similar are these schemas overall?” The **node-level V2 method is the better diagnostic measure** for “Where are the differences?”

This is consistent with the existing final-report guide: neither score alone proves behavioral equivalence, and both should be interpreted together. A high score indicates feature or structural closeness under the generated representation, not that the two schemas accept exactly the same JSON instances.

## Supporting Reports

- [Existing comparison guide](./feature-vs-node-comparison-guide.md)
- [Existing overall feature report](../Experiments/overall-feature-comparison-report.md)
- [Full-feature V2 reports](../Experiments/full_fetures_v2)
- [Node-level V2 reports](../Experiments/node_v2)
