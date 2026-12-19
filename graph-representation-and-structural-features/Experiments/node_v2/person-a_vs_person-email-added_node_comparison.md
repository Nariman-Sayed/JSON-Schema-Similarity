# Node-Level Schema Comparison

**Schema A:** person-a
**Schema B:** person-email-added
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
| Nodes in A | 5 |
| Nodes in B | 6 |
| Matched node pairs | 5 |
| Unmatched nodes in A | 0 |
| Unmatched nodes in B | 1 |
| Node-level similarity | 0.7375 |
| Node-level similarity percentage | 73.75% |

## Matched Nodes

| Node A | Type A | Node B | Type B | Similarity |
|---|---|---|---|---:|
| 1 | unspecified | 1 | unspecified | 100.00% |
| 3 | string | 4 | string | 100.00% |
| root | unspecified | root | unspecified | 100.00% |
| 0 | object | 0 | object | 75.86% |
| 2 | integer | 2 | integer | 66.67% |

## Matched Node Feature Details

### Match 1: A:1 (unspecified) vs B:1 (unspecified)
**Similarity:** 100.00%

**Shared features**
- `node:unspecified` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 2: A:3 (string) vs B:4 (string)
**Similarity:** 100.00%

**Shared features**
- `constraint:minLength=0` (A count: 1, B count: 1)
- `node:string` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 3: A:root (unspecified) vs B:root (unspecified)
**Similarity:** 100.00%

**Shared features**
- `edge:unspecified->object` (A count: 1, B count: 1)
- `edge_path:extends/0:unspecified->object` (A count: 1, B count: 1)
- `node:unspecified` (A count: 1, B count: 1)
- `reference:unspecified->object` (A count: 1, B count: 1)
- `reference_path:extends/0` (A count: 1, B count: 1)
- `relationship:extends` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 4: A:0 (object) vs B:0 (object)
**Similarity:** 75.86%

**Shared features**
- `additionalProperties:reference` (A count: 1, B count: 1)
- `additionalProperties:schema` (A count: 1, B count: 1)
- `edge:object->integer` (A count: 1, B count: 1)
- `edge:object->string` (A count: 1, B count: 2)
- `edge:object->unspecified` (A count: 1, B count: 1)
- `edge_path:additionalProperties:object->unspecified` (A count: 1, B count: 1)
- `edge_path:properties/age:object->integer` (A count: 1, B count: 1)
- `edge_path:properties/name:object->string` (A count: 1, B count: 1)
- `edge_property:age` (A count: 1, B count: 1)
- `edge_property:name` (A count: 1, B count: 1)
- `node:object` (A count: 1, B count: 1)
- `optional:age` (A count: 1, B count: 1)
- `optional:name` (A count: 1, B count: 1)
- `property:age` (A count: 1, B count: 1)
- `property:name` (A count: 1, B count: 1)
- `property_constraint:age:required=false` (A count: 1, B count: 1)
- `property_constraint:name:required=false` (A count: 1, B count: 1)
- `property_edge:age:object->integer` (A count: 1, B count: 1)
- `property_edge:name:object->string` (A count: 1, B count: 1)
- `relationship:additionalProperties` (A count: 1, B count: 1)
- `root_reference:object` (A count: 1, B count: 1)
- `root_reference_path:extends/0` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- `edge:object->string` (A count: 1, B count: 2)
- `edge_path:properties/email:object->string` (A count: 0, B count: 1)
- `edge_property:email` (A count: 0, B count: 1)
- `optional:email` (A count: 0, B count: 1)
- `property:email` (A count: 0, B count: 1)
- `property_constraint:email:required=false` (A count: 0, B count: 1)
- `property_edge:email:object->string` (A count: 0, B count: 1)

### Match 5: A:2 (integer) vs B:2 (integer)
**Similarity:** 66.67%

**Shared features**
- `constraint:divisibleBy=1` (A count: 1, B count: 1)
- `node:integer` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- `constraint:minimum=0` (A count: 1, B count: 0)

**Features with a higher count in B or only in B**
- None

## Unmatched Nodes in A

- None

## Unmatched Nodes in B

- Node 3 (string)
