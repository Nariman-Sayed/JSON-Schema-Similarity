# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `oneof-updated-v2-graph`
- Schema B: `oneof-b-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 57 |
| Features in B | 54 |
| Shared features (intersection) | 50 |
| Total unique features (union) | 61 |
| Jaccard similarity | 0.8197 |
| Jaccard similarity percentage | 81.97% |
| Weighted shared count (sum of minimums) | 65 |
| Weighted total count (sum of maximums) | 73 |
| Weighted Jaccard similarity | 0.8904 |
| Weighted Jaccard percentage | 89.04% |

## Shared Features

- `additionalProperties:reference`
- `additionalProperties:schema`
- `constraint:enum=[false,true]`
- `constraint:enum=[null]`
- `constraint:minItems=0`
- `constraint:minLength=0`
- `constraint:uniqueItems=false`
- `edge:array->unspecified`
- `edge:object->unspecified`
- `edge:unspecified->array`
- `edge:unspecified->object`
- `edge:unspecified->string count=2`
- `edge:unspecified->unspecified count=3`
- `edge_path:additionalProperties:object->unspecified`
- `edge_path:extends/0:unspecified->unspecified`
- `edge_path:items:array->unspecified`
- `edge_path:type/0:unspecified->unspecified`
- `edge_path:type/1:unspecified->unspecified`
- `edge_path:type/2:unspecified->object`
- `edge_path:type/3:unspecified->array`
- `edge_path:type/4:unspecified->string`
- `edge_path:type/5:unspecified->number`
- `edge_path:x-oneOf/0:unspecified->string`
- `node:array`
- `node:object`
- `node:string count=2`
- `node:unspecified count=5`
- `reference:array->unspecified`
- `reference:object->unspecified`
- `reference:unspecified->array`
- `reference:unspecified->object`
- `reference:unspecified->string count=2`
- `reference:unspecified->unspecified count=3`
- `reference_path:additionalProperties`
- `reference_path:extends/0`
- `reference_path:items`
- `reference_path:type/0`
- `reference_path:type/1`
- `reference_path:type/2`
- `reference_path:type/3`
- `reference_path:type/4`
- `reference_path:type/5`
- `reference_path:x-oneOf/0`
- `reference_path:x-oneOf/1`
- `relationship:additionalProperties`
- `relationship:extends`
- `relationship:items`
- `relationship:oneOf count=2`
- `root_reference:unspecified`
- `root_reference_path:extends/0`

## Features Only in Schema A

- `edge:unspecified->integer`
- `edge:unspecified->number`
- `edge_path:x-oneOf/1:unspecified->integer`
- `node:integer`
- `node:number`
- `reference:unspecified->integer`
- `reference:unspecified->number`

## Features Only in Schema B

- `edge:unspecified->number count=2`
- `edge_path:x-oneOf/1:unspecified->number`
- `node:number count=2`
- `reference:unspecified->number count=2`

## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `edge:unspecified->integer` | 1 | 0 |
| `edge:unspecified->number` | 1 | 2 |
| `edge_path:x-oneOf/1:unspecified->integer` | 1 | 0 |
| `edge_path:x-oneOf/1:unspecified->number` | 0 | 1 |
| `node:integer` | 1 | 0 |
| `node:number` | 1 | 2 |
| `reference:unspecified->integer` | 1 | 0 |
| `reference:unspecified->number` | 1 | 2 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 50 / 61 = 0.8197

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 65 / 73 = 0.8904

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 81.97% of their combined unique features when feature presence is considered.

Weighted Jaccard is 89.04%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////