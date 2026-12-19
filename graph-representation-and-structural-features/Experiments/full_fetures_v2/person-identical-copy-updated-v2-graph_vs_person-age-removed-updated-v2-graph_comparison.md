# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-identical-copy-updated-v2-graph`
- Schema B: `person-age-removed-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 36 |
| Features in B | 26 |
| Shared features (intersection) | 26 |
| Total unique features (union) | 36 |
| Jaccard similarity | 0.7222 |
| Jaccard similarity percentage | 72.22% |
| Weighted shared count (sum of minimums) | 28 |
| Weighted total count (sum of maximums) | 39 |
| Weighted Jaccard similarity | 0.7179 |
| Weighted Jaccard percentage | 71.79% |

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
- `edge_property:name`
- `node:object`
- `node:string`
- `node:unspecified count=2`
- `property:name`
- `property_constraint:name:required=false count=2`
- `property_edge:name:object->string`
- `reference:object->string`
- `reference:object->unspecified`
- `reference:unspecified->object`
- `reference_path:additionalProperties`
- `reference_path:extends/0`
- `reference_path:properties/name`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`
- `root_reference_path:extends/0`

## Features Only in Schema A

- `constraint:divisibleBy=1`
- `edge:object->integer`
- `edge_path:properties/age:object->integer`
- `edge_property:age`
- `node:integer`
- `property:age`
- `property_constraint:age:required=false count=2`
- `property_edge:age:object->integer`
- `reference:object->integer`
- `reference_path:properties/age`

## Features Only in Schema B


## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `constraint:divisibleBy=1` | 1 | 0 |
| `edge:object->integer` | 1 | 0 |
| `edge_path:properties/age:object->integer` | 1 | 0 |
| `edge_property:age` | 1 | 0 |
| `node:integer` | 1 | 0 |
| `property:age` | 1 | 0 |
| `property_constraint:age:required=false` | 2 | 0 |
| `property_edge:age:object->integer` | 1 | 0 |
| `reference:object->integer` | 1 | 0 |
| `reference_path:properties/age` | 1 | 0 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 26 / 36 = 0.7222

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 28 / 39 = 0.7179

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 72.22% of their combined unique features when feature presence is considered.

Weighted Jaccard is 71.79%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////