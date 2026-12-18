# Node-Level Schema Comparison

**Schema A:** address-inline
**Schema B:** address-ref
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
| Nodes in B | 5 |
| Matched node pairs | 5 |
| Unmatched nodes in A | 0 |
| Unmatched nodes in B | 0 |
| Node-level similarity | 0.9857 |
| Node-level similarity percentage | 98.57% |

## Matched Nodes

| Node A | Type A | Node B | Type B | Similarity |
|---|---|---|---|---:|
| 1 | unspecified | 1 | unspecified | 100.00% |
| 2 | object | 2 | object | 100.00% |
| 3 | string | 3 | string | 100.00% |
| root | unspecified | root | unspecified | 100.00% |
| 0 | object | 0 | object | 92.86% |

## Matched Node Feature Details

### Match 1: A:1 (unspecified) vs B:1 (unspecified)
**Similarity:** 100.00%

**Shared features**
- `node:unspecified` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 2: A:2 (object) vs B:2 (object)
**Similarity:** 100.00%

**Shared features**
- `additionalProperties:reference` (A count: 1, B count: 1)
- `additionalProperties:schema` (A count: 1, B count: 1)
- `edge:object->string` (A count: 2, B count: 2)
- `edge:object->unspecified` (A count: 1, B count: 1)
- `edge_path:additionalProperties:object->unspecified` (A count: 1, B count: 1)
- `edge_path:properties/city:object->string` (A count: 1, B count: 1)
- `edge_path:properties/street:object->string` (A count: 1, B count: 1)
- `edge_property:city` (A count: 1, B count: 1)
- `edge_property:street` (A count: 1, B count: 1)
- `node:object` (A count: 1, B count: 1)
- `optional:city` (A count: 1, B count: 1)
- `optional:street` (A count: 1, B count: 1)
- `property:city` (A count: 1, B count: 1)
- `property:street` (A count: 1, B count: 1)
- `property_constraint:city:required=false` (A count: 1, B count: 1)
- `property_constraint:street:required=false` (A count: 1, B count: 1)
- `property_edge:city:object->string` (A count: 1, B count: 1)
- `property_edge:street:object->string` (A count: 1, B count: 1)
- `relationship:additionalProperties` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 3: A:3 (string) vs B:3 (string)
**Similarity:** 100.00%

**Shared features**
- `constraint:minLength=0` (A count: 1, B count: 1)
- `node:string` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 4: A:root (unspecified) vs B:root (unspecified)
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

### Match 5: A:0 (object) vs B:0 (object)
**Similarity:** 92.86%

**Shared features**
- `additionalProperties:reference` (A count: 1, B count: 1)
- `additionalProperties:schema` (A count: 1, B count: 1)
- `edge:object->object` (A count: 1, B count: 1)
- `edge:object->unspecified` (A count: 1, B count: 1)
- `edge_path:additionalProperties:object->unspecified` (A count: 1, B count: 1)
- `edge_path:properties/address:object->object` (A count: 1, B count: 1)
- `edge_property:address` (A count: 1, B count: 1)
- `node:object` (A count: 1, B count: 1)
- `property:address` (A count: 1, B count: 1)
- `property_edge:address:object->object` (A count: 1, B count: 1)
- `relationship:additionalProperties` (A count: 1, B count: 1)
- `root_reference:object` (A count: 1, B count: 1)
- `root_reference_path:extends/0` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- `property_constraint:address:required=["street"]` (A count: 1, B count: 0)

**Features with a higher count in B or only in B**
- None

## Unmatched Nodes in A

- None

## Unmatched Nodes in B

- None
