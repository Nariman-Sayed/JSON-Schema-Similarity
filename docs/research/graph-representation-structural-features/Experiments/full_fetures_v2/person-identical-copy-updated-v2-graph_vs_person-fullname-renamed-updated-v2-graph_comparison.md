# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-identical-copy-updated-v2-graph`
- Schema B: `person-fullname-renamed-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 36 |
| Features in B | 36 |
| Shared features (intersection) | 30 |
| Total unique features (union) | 42 |
| Jaccard similarity | 0.7143 |
| Jaccard similarity percentage | 71.43% |
| Weighted shared count (sum of minimums) | 32 |
| Weighted total count (sum of maximums) | 46 |
| Weighted Jaccard similarity | 0.6957 |
| Weighted Jaccard percentage | 69.57% |

## Shared Features

- `additionalProperties:reference`
- `additionalProperties:schema`
- `constraint:divisibleBy=1`
- `constraint:minLength=0`
- `edge:object->integer`
- `edge:object->string`
- `edge:object->unspecified`
- `edge:unspecified->object`
- `edge_path:additionalProperties:object->unspecified`
- `edge_path:extends/0:unspecified->object`
- `edge_path:properties/age:object->integer`
- `edge_property:age`
- `node:integer`
- `node:object`
- `node:string`
- `node:unspecified count=2`
- `property:age`
- `property_constraint:age:required=false count=2`
- `property_edge:age:object->integer`
- `reference:object->integer`
- `reference:object->string`
- `reference:object->unspecified`
- `reference:unspecified->object`
- `reference_path:additionalProperties`
- `reference_path:extends/0`
- `reference_path:properties/age`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`
- `root_reference_path:extends/0`

## Features Only in Schema A

- `edge_path:properties/name:object->string`
- `edge_property:name`
- `property:name`
- `property_constraint:name:required=false count=2`
- `property_edge:name:object->string`
- `reference_path:properties/name`

## Features Only in Schema B

- `edge_path:properties/fullName:object->string`
- `edge_property:fullName`
- `property:fullName`
- `property_constraint:fullName:required=false count=2`
- `property_edge:fullName:object->string`
- `reference_path:properties/fullName`

## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `edge_path:properties/fullName:object->string` | 0 | 1 |
| `edge_path:properties/name:object->string` | 1 | 0 |
| `edge_property:fullName` | 0 | 1 |
| `edge_property:name` | 1 | 0 |
| `property:fullName` | 0 | 1 |
| `property:name` | 1 | 0 |
| `property_constraint:fullName:required=false` | 0 | 2 |
| `property_constraint:name:required=false` | 2 | 0 |
| `property_edge:fullName:object->string` | 0 | 1 |
| `property_edge:name:object->string` | 1 | 0 |
| `reference_path:properties/fullName` | 0 | 1 |
| `reference_path:properties/name` | 1 | 0 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 30 / 42 = 0.7143

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 32 / 46 = 0.6957

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 71.43% of their combined unique features when feature presence is considered.

Weighted Jaccard is 69.57%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////