# Node-Level Schema Comparison

**Schema A:** oneof
**Schema B:** oneof-b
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
| Nodes in A | 11 |
| Nodes in B | 11 |
| Matched node pairs | 10 |
| Unmatched nodes in A | 1 |
| Unmatched nodes in B | 1 |
| Node-level similarity | 0.8881 |
| Node-level similarity percentage | 88.81% |

## Matched Nodes

| Node A | Type A | Node B | Type B | Similarity |
|---|---|---|---|---:|
| 1 | unspecified | 1 | unspecified | 100.00% |
| 2 | unspecified | 2 | unspecified | 100.00% |
| 3 | object | 3 | object | 100.00% |
| 4 | unspecified | 4 | unspecified | 100.00% |
| 5 | array | 5 | array | 100.00% |
| 6 | string | 6 | string | 100.00% |
| 7 | number | 7 | number | 100.00% |
| inline_1 | string | inline_1 | string | 100.00% |
| root | unspecified | root | unspecified | 100.00% |
| 0 | unspecified | 0 | unspecified | 76.92% |

## Matched Node Feature Details

### Match 1: A:1 (unspecified) vs B:1 (unspecified)
**Similarity:** 100.00%

**Shared features**
- `constraint:enum=[null]` (A count: 1, B count: 1)
- `node:unspecified` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 2: A:2 (unspecified) vs B:2 (unspecified)
**Similarity:** 100.00%

**Shared features**
- `constraint:enum=[false, true]` (A count: 1, B count: 1)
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
- `edge:object->unspecified` (A count: 1, B count: 1)
- `edge_path:additionalProperties:object->unspecified` (A count: 1, B count: 1)
- `node:object` (A count: 1, B count: 1)
- `relationship:additionalProperties` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 4: A:4 (unspecified) vs B:4 (unspecified)
**Similarity:** 100.00%

**Shared features**
- `node:unspecified` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 5: A:5 (array) vs B:5 (array)
**Similarity:** 100.00%

**Shared features**
- `constraint:items={"$ref": "#/definitions/4"}` (A count: 1, B count: 1)
- `constraint:minItems=0` (A count: 1, B count: 1)
- `constraint:uniqueItems=false` (A count: 1, B count: 1)
- `edge:array->unspecified` (A count: 1, B count: 1)
- `edge_path:items:array->unspecified` (A count: 1, B count: 1)
- `node:array` (A count: 1, B count: 1)
- `relationship:items` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 6: A:6 (string) vs B:6 (string)
**Similarity:** 100.00%

**Shared features**
- `constraint:minLength=0` (A count: 1, B count: 1)
- `node:string` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 7: A:7 (number) vs B:7 (number)
**Similarity:** 100.00%

**Shared features**
- `node:number` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 8: A:inline_1 (string) vs B:inline_1 (string)
**Similarity:** 100.00%

**Shared features**
- `node:string` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 9: A:root (unspecified) vs B:root (unspecified)
**Similarity:** 100.00%

**Shared features**
- `edge:unspecified->unspecified` (A count: 1, B count: 1)
- `edge_path:extends/0:unspecified->unspecified` (A count: 1, B count: 1)
- `node:unspecified` (A count: 1, B count: 1)
- `reference:unspecified->unspecified` (A count: 1, B count: 1)
- `reference_path:extends/0` (A count: 1, B count: 1)
- `relationship:extends` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- None

**Features with a higher count in B or only in B**
- None

### Match 10: A:0 (unspecified) vs B:0 (unspecified)
**Similarity:** 76.92%

**Shared features**
- `constraint:original_type=[{"$ref": "#/definitions/1"}, {"$ref": "#/definitions/2"}, {"$ref": "#/definitions/3"}, {"$ref": "#/definitions/5"}, {"$ref": "#/definitions/6"}, {"$ref": "#/definitions/7"}]` (A count: 1, B count: 1)
- `edge:unspecified->array` (A count: 1, B count: 1)
- `edge:unspecified->number` (A count: 1, B count: 2)
- `edge:unspecified->object` (A count: 1, B count: 1)
- `edge:unspecified->string` (A count: 2, B count: 2)
- `edge:unspecified->unspecified` (A count: 2, B count: 2)
- `edge_path:type/0:unspecified->unspecified` (A count: 1, B count: 1)
- `edge_path:type/1:unspecified->unspecified` (A count: 1, B count: 1)
- `edge_path:type/2:unspecified->object` (A count: 1, B count: 1)
- `edge_path:type/3:unspecified->array` (A count: 1, B count: 1)
- `edge_path:type/4:unspecified->string` (A count: 1, B count: 1)
- `edge_path:type/5:unspecified->number` (A count: 1, B count: 1)
- `edge_path:x-oneOf/0:unspecified->string` (A count: 1, B count: 1)
- `node:unspecified` (A count: 1, B count: 1)
- `relationship:oneOf` (A count: 2, B count: 2)
- `root_reference:unspecified` (A count: 1, B count: 1)
- `root_reference_path:extends/0` (A count: 1, B count: 1)

**Features with a higher count in A or only in A**
- `constraint:x-oneOf=[{"type": "string"}, {"type": "integer"}]` (A count: 1, B count: 0)
- `edge:unspecified->integer` (A count: 1, B count: 0)
- `edge_path:x-oneOf/1:unspecified->integer` (A count: 1, B count: 0)

**Features with a higher count in B or only in B**
- `constraint:x-oneOf=[{"type": "string"}, {"type": "number"}]` (A count: 0, B count: 1)
- `edge:unspecified->number` (A count: 1, B count: 2)
- `edge_path:x-oneOf/1:unspecified->number` (A count: 0, B count: 1)

## Unmatched Nodes in A

- Node inline_2 (integer)

## Unmatched Nodes in B

- Node inline_2 (number)
