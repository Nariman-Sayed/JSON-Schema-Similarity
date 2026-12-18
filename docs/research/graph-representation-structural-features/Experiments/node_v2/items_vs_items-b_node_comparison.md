# Node-Level Schema Comparison

**Schema A:** items
**Schema B:** items-b
**Date:** 2026-12-02 18:28

## Comparison method

- Compares the complete node-level feature set.
- Uses feature occurrence counts from `feature_counts`.
- Calculates count-based Jaccard similarity for every node pair.
- Uses greedy one-to-one matching, highest similarity first.
- Zero-similarity pairs are left unmatched.
- Unmatched nodes contribute zero to the overall similarity.

## Comparison Summary

| Metric | Result |
|---|---:|
| Nodes in A | 3 |
| Nodes in B | 3 |
| Matched node pairs | 3 |
| Unmatched nodes in A | 0 |
| Unmatched nodes in B | 0 |
| Node-level similarity | 0.7727 |
| Node-level similarity percentage | 77.27% |

## Matched Nodes

| Node A | Type A | Node B | Type B | Similarity |
|---|---|---|---|---:|
| root | unspecified | root | unspecified | 100.00% |
| 0 | array | 0 | array | 81.82% |
| 1 | integer | 1 | integer | 50.00% |

## Matched Node Feature Details

### Match 1: A:root (unspecified) vs B:root (unspecified)
**Similarity:** 100.00%

**Shared features**
- `edge:unspecified->array` (A count: 1, B count: 1)
- `edge_path:extends/0:unspecified->array` (A count: 1, B count: 1)
- `node:unspecified` (A count: 1, B count: 1)
- `reference:unspecified->array` (A count: 1, B count: 1)
- `reference_path:extends/0` (A count: 1, B count: 1)
- `relationship:extends` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 2: A:0 (array) vs B:0 (array)
**Similarity:** 81.82%

**Shared features**
- `constraint:items={"$ref": "#/definitions/1"}` (A count: 1, B count: 1)
- `constraint:minItems=1` (A count: 1, B count: 1)
- `constraint:uniqueItems=false` (A count: 1, B count: 1)
- `edge:array->integer` (A count: 1, B count: 1)
- `edge_path:items:array->integer` (A count: 1, B count: 1)
- `node:array` (A count: 1, B count: 1)
- `relationship:items` (A count: 1, B count: 1)
- `root_reference:array` (A count: 1, B count: 1)
- `root_reference_path:extends/0` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- `constraint:maxItems=10` (A count: 1, B count: 0)

**Features with a higher count in B or only in B**
- `constraint:maxItems=7` (A count: 0, B count: 1)

### Match 3: A:1 (integer) vs B:1 (integer)
**Similarity:** 50.00%

**Shared features**
- `constraint:divisibleBy=1` (A count: 1, B count: 1)
- `node:integer` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- `constraint:minimum=0` (A count: 1, B count: 0)

**Features with a higher count in B or only in B**
- `constraint:minimum=5` (A count: 0, B count: 1)

## Unmatched Nodes in A

- None

## Unmatched Nodes in B

- None
