# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `items-updated-v2-graph`
- Schema B: `items-b-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 20 |
| Features in B | 20 |
| Shared features (intersection) | 18 |
| Total unique features (union) | 22 |
| Jaccard similarity | 0.8182 |
| Jaccard similarity percentage | 81.82% |
| Weighted shared count (sum of minimums) | 18 |
| Weighted total count (sum of maximums) | 22 |
| Weighted Jaccard similarity | 0.8182 |
| Weighted Jaccard percentage | 81.82% |

## Shared Features

- `constraint:divisibleBy=1`
- `constraint:minItems=1`
- `constraint:uniqueItems=false`
- `edge:array->integer`
- `edge:unspecified->array`
- `edge_path:extends/0:unspecified->array`
- `edge_path:items:array->integer`
- `node:array`
- `node:integer`
- `node:unspecified`
- `reference:array->integer`
- `reference:unspecified->array`
- `reference_path:extends/0`
- `reference_path:items`
- `relationship:extends`
- `relationship:items`
- `root_reference:array`
- `root_reference_path:extends/0`

## Features Only in Schema A

- `constraint:maxItems=10`
- `constraint:minimum=0`

## Features Only in Schema B

- `constraint:maxItems=7`
- `constraint:minimum=5`

## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `constraint:maxItems=10` | 1 | 0 |
| `constraint:maxItems=7` | 0 | 1 |
| `constraint:minimum=0` | 1 | 0 |
| `constraint:minimum=5` | 0 | 1 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 18 / 22 = 0.8182

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 18 / 22 = 0.8182

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 81.82% of their combined unique features when feature presence is considered.

Weighted Jaccard is 81.82%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////