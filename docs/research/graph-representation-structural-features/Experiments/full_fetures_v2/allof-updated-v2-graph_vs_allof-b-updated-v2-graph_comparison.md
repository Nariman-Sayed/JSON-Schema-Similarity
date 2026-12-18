# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `allof-updated-v2-graph`
- Schema B: `allof-b-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 71 |
| Features in B | 70 |
| Shared features (intersection) | 64 |
| Total unique features (union) | 77 |
| Jaccard similarity | 0.8312 |
| Jaccard similarity percentage | 83.12% |
| Weighted shared count (sum of minimums) | 81 |
| Weighted total count (sum of maximums) | 93 |
| Weighted Jaccard similarity | 0.8710 |
| Weighted Jaccard percentage | 87.10% |

## Shared Features

- `additionalProperties:reference`
- `additionalProperties:schema`
- `constraint:enum=[false,true]`
- `constraint:enum=[null]`
- `constraint:minItems=0`
- `constraint:minLength=0`
- `constraint:uniqueItems=false`
- `edge:array->unspecified`
- `edge:object->string`
- `edge:object->unspecified`
- `edge:unspecified->array`
- `edge:unspecified->number`
- `edge:unspecified->object count=3`
- `edge:unspecified->string`
- `edge:unspecified->unspecified count=3`
- `edge_path:additionalProperties:object->unspecified`
- `edge_path:extends/0:unspecified->unspecified`
- `edge_path:items:array->unspecified`
- `edge_path:properties/name:object->string`
- `edge_path:type/0:unspecified->unspecified`
- `edge_path:type/1:unspecified->unspecified`
- `edge_path:type/2:unspecified->object`
- `edge_path:type/3:unspecified->array`
- `edge_path:type/4:unspecified->string`
- `edge_path:type/5:unspecified->number`
- `edge_path:x-allOf/0:unspecified->object`
- `edge_path:x-allOf/1:unspecified->object`
- `edge_property:age`
- `edge_property:name`
- `node:array`
- `node:object count=3`
- `node:string count=2`
- `node:unspecified count=5`
- `property:age`
- `property:name`
- `property_constraint:name:type=string`
- `property_edge:name:object->string`
- `reference:array->unspecified`
- `reference:object->string`
- `reference:object->unspecified`
- `reference:unspecified->array`
- `reference:unspecified->number`
- `reference:unspecified->object count=3`
- `reference:unspecified->string`
- `reference:unspecified->unspecified count=3`
- `reference_path:additionalProperties`
- `reference_path:extends/0`
- `reference_path:items`
- `reference_path:properties/age`
- `reference_path:properties/name`
- `reference_path:type/0`
- `reference_path:type/1`
- `reference_path:type/2`
- `reference_path:type/3`
- `reference_path:type/4`
- `reference_path:type/5`
- `reference_path:x-allOf/0`
- `reference_path:x-allOf/1`
- `relationship:additionalProperties`
- `relationship:allOf count=2`
- `relationship:extends`
- `relationship:items`
- `root_reference:unspecified`
- `root_reference_path:extends/0`

## Features Only in Schema A

- `edge:object->integer`
- `edge_path:properties/age:object->integer`
- `node:integer`
- `node:number`
- `property_constraint:age:type=integer`
- `property_edge:age:object->integer`
- `reference:object->integer`

## Features Only in Schema B

- `edge:object->number`
- `edge_path:properties/age:object->number`
- `node:number count=2`
- `property_constraint:age:type=number`
- `property_edge:age:object->number`
- `reference:object->number`

## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `edge:object->integer` | 1 | 0 |
| `edge:object->number` | 0 | 1 |
| `edge_path:properties/age:object->integer` | 1 | 0 |
| `edge_path:properties/age:object->number` | 0 | 1 |
| `node:integer` | 1 | 0 |
| `node:number` | 1 | 2 |
| `property_constraint:age:type=integer` | 1 | 0 |
| `property_constraint:age:type=number` | 0 | 1 |
| `property_edge:age:object->integer` | 1 | 0 |
| `property_edge:age:object->number` | 0 | 1 |
| `reference:object->integer` | 1 | 0 |
| `reference:object->number` | 0 | 1 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 64 / 77 = 0.8312

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 81 / 93 = 0.8710

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 83.12% of their combined unique features when feature presence is considered.

Weighted Jaccard is 87.10%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////