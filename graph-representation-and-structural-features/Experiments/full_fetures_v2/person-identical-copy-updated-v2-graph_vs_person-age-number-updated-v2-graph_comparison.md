# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-identical-copy-updated-v2-graph`
- Schema B: `person-age-number-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 36 |
| Features in B | 35 |
| Shared features (intersection) | 30 |
| Total unique features (union) | 41 |
| Jaccard similarity | 0.7317 |
| Jaccard similarity percentage | 73.17% |
| Weighted shared count (sum of minimums) | 33 |
| Weighted total count (sum of maximums) | 44 |
| Weighted Jaccard similarity | 0.7500 |
| Weighted Jaccard percentage | 75.00% |

## Shared Features

- `additionalProperties:reference`
- `additionalProperties:schema`
- `constraint:minLength=0`
- `edge:object->string`
- `edge:object->unspecified`
- `edge:unspecified->object`
- `edge_path:additionalProperties:object->unspecified`
- `edge_path:extends/0:unspecified->object`
- `edge_path:properties/name:object->string`
- `edge_property:age`
- `edge_property:name`
- `node:object`
- `node:string`
- `node:unspecified count=2`
- `property:age`
- `property:name`
- `property_constraint:age:required=false count=2`
- `property_constraint:name:required=false count=2`
- `property_edge:name:object->string`
- `reference:object->string`
- `reference:object->unspecified`
- `reference:unspecified->object`
- `reference_path:additionalProperties`
- `reference_path:extends/0`
- `reference_path:properties/age`
- `reference_path:properties/name`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`
- `root_reference_path:extends/0`

## Features Only in Schema A

- `constraint:divisibleBy=1`
- `edge:object->integer`
- `edge_path:properties/age:object->integer`
- `node:integer`
- `property_edge:age:object->integer`
- `reference:object->integer`

## Features Only in Schema B

- `edge:object->number`
- `edge_path:properties/age:object->number`
- `node:number`
- `property_edge:age:object->number`
- `reference:object->number`

## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `constraint:divisibleBy=1` | 1 | 0 |
| `edge:object->integer` | 1 | 0 |
| `edge:object->number` | 0 | 1 |
| `edge_path:properties/age:object->integer` | 1 | 0 |
| `edge_path:properties/age:object->number` | 0 | 1 |
| `node:integer` | 1 | 0 |
| `node:number` | 0 | 1 |
| `property_edge:age:object->integer` | 1 | 0 |
| `property_edge:age:object->number` | 0 | 1 |
| `reference:object->integer` | 1 | 0 |
| `reference:object->number` | 0 | 1 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 30 / 41 = 0.7317

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 33 / 44 = 0.7500

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 73.17% of their combined unique features when feature presence is considered.

Weighted Jaccard is 75.00%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////