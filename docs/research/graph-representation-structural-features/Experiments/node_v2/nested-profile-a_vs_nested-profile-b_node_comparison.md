# Node-Level Schema Comparison

**Schema A:** nested-profile-a
**Schema B:** nested-profile-b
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
| Nodes in A | 7 |
| Nodes in B | 7 |
| Matched node pairs | 7 |
| Unmatched nodes in A | 0 |
| Unmatched nodes in B | 0 |
| Node-level similarity | 0.9796 |
| Node-level similarity percentage | 97.96% |

## Matched Nodes

| Node A | Type A | Node B | Type B | Similarity |
|---|---|---|---|---:|
| 0 | object | 0 | object | 100.00% |
| 1 | unspecified | 1 | unspecified | 100.00% |
| 3 | object | 3 | object | 100.00% |
| 4 | string | 4 | string | 100.00% |
| 5 | string | 5 | string | 100.00% |
| root | unspecified | root | unspecified | 100.00% |
| 2 | object | 2 | object | 85.71% |

## Matched Node Feature Details

### Match 1: A:0 (object) vs B:0 (object)
**Similarity:** 100.00%

**Shared features**
- `additionalProperties:reference` (A count: 1, B count: 1)
- `additionalProperties:schema` (A count: 1, B count: 1)
- `edge:object->object` (A count: 1, B count: 1)
- `edge:object->unspecified` (A count: 1, B count: 1)
- `edge_path:additionalProperties:object->unspecified` (A count: 1, B count: 1)
- `edge_path:properties/profile:object->object` (A count: 1, B count: 1)
- `edge_property:profile` (A count: 1, B count: 1)
- `node:object` (A count: 1, B count: 1)
- `optional:profile` (A count: 1, B count: 1)
- `property:profile` (A count: 1, B count: 1)
- `property_constraint:profile:required=false` (A count: 1, B count: 1)
- `property_edge:profile:object->object` (A count: 1, B count: 1)
- `relationship:additionalProperties` (A count: 1, B count: 1)
- `root_reference:object` (A count: 1, B count: 1)
- `root_reference_path:extends/0` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 2: A:1 (unspecified) vs B:1 (unspecified)
**Similarity:** 100.00%

**Shared features**
- `node:unspecified` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 3: A:3 (object) vs B:3 (object)
**Similarity:** 100.00%

**Shared features**
- `additionalProperties:reference` (A count: 1, B count: 1)
- `additionalProperties:schema` (A count: 1, B count: 1)
- `edge:object->string` (A count: 1, B count: 1)
- `edge:object->unspecified` (A count: 1, B count: 1)
- `edge_path:additionalProperties:object->unspecified` (A count: 1, B count: 1)
- `edge_path:properties/email:object->string` (A count: 1, B count: 1)
- `edge_property:email` (A count: 1, B count: 1)
- `node:object` (A count: 1, B count: 1)
- `optional:email` (A count: 1, B count: 1)
- `property:email` (A count: 1, B count: 1)
- `property_constraint:email:required=false` (A count: 1, B count: 1)
- `property_edge:email:object->string` (A count: 1, B count: 1)
- `relationship:additionalProperties` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 4: A:4 (string) vs B:4 (string)
**Similarity:** 100.00%

**Shared features**
- `constraint:format=email` (A count: 1, B count: 1)
- `constraint:minLength=0` (A count: 1, B count: 1)
- `node:string` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 5: A:5 (string) vs B:5 (string)
**Similarity:** 100.00%

**Shared features**
- `constraint:minLength=0` (A count: 1, B count: 1)
- `node:string` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 6: A:root (unspecified) vs B:root (unspecified)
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

### Match 7: A:2 (object) vs B:2 (object)
**Similarity:** 85.71%

**Shared features**
- `additionalProperties:reference` (A count: 1, B count: 1)
- `additionalProperties:schema` (A count: 1, B count: 1)
- `edge:object->object` (A count: 1, B count: 1)
- `edge:object->string` (A count: 1, B count: 1)
- `edge:object->unspecified` (A count: 1, B count: 1)
- `edge_path:additionalProperties:object->unspecified` (A count: 1, B count: 1)
- `edge_path:properties/contact:object->object` (A count: 1, B count: 1)
- `edge_path:properties/displayName:object->string` (A count: 1, B count: 1)
- `edge_property:contact` (A count: 1, B count: 1)
- `edge_property:displayName` (A count: 1, B count: 1)
- `node:object` (A count: 1, B count: 1)
- `optional:displayName` (A count: 1, B count: 1)
- `property:contact` (A count: 1, B count: 1)
- `property:displayName` (A count: 1, B count: 1)
- `property_constraint:displayName:required=false` (A count: 1, B count: 1)
- `property_edge:contact:object->object` (A count: 1, B count: 1)
- `property_edge:displayName:object->string` (A count: 1, B count: 1)
- `relationship:additionalProperties` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- `optional:contact` (A count: 1, B count: 0)
- `property_constraint:contact:required=false` (A count: 1, B count: 0)

**Features with a higher count in B or only in B**
- `property_constraint:contact:required=["email"]` (A count: 0, B count: 1)

## Unmatched Nodes in A

- None

## Unmatched Nodes in B

- None
