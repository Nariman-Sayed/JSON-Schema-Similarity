# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-identical-copy-updated-v2-graph`
- Schema B: `person-email-added-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 36 |
| Features in B | 43 |
| Shared features (intersection) | 32 |
| Total unique features (union) | 47 |
| Jaccard similarity | 0.6809 |
| Jaccard similarity percentage | 68.09% |
| Weighted shared count (sum of minimums) | 39 |
| Weighted total count (sum of maximums) | 51 |
| Weighted Jaccard similarity | 0.7647 |
| Weighted Jaccard percentage | 76.47% |

## Shared Features

- `additionalProperties:reference`
- `additionalProperties:schema`
- `constraint:divisibleBy=1`
- `edge:object->integer`
- `edge:object->unspecified`
- `edge:unspecified->object`
- `edge_path:additionalProperties:object->unspecified`
- `edge_path:extends/0:unspecified->object`
- `edge_path:properties/age:object->integer`
- `edge_path:properties/name:object->string`
- `edge_property:age`
- `edge_property:name`
- `node:integer`
- `node:object`
- `node:unspecified count=2`
- `property:age`
- `property:name`
- `property_constraint:age:required=false count=2`
- `property_constraint:name:required=false count=2`
- `property_edge:age:object->integer`
- `property_edge:name:object->string`
- `reference:object->integer`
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

- `constraint:minLength=0`
- `edge:object->string`
- `node:string`
- `reference:object->string`

## Features Only in Schema B

- `constraint:format=email`
- `constraint:minLength=0 count=2`
- `edge:object->string count=2`
- `edge_path:properties/email:object->string`
- `edge_property:email`
- `node:string count=2`
- `property:email`
- `property_constraint:email:required=false count=2`
- `property_edge:email:object->string`
- `reference:object->string count=2`
- `reference_path:properties/email`

## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `constraint:format=email` | 0 | 1 |
| `constraint:minLength=0` | 1 | 2 |
| `edge:object->string` | 1 | 2 |
| `edge_path:properties/email:object->string` | 0 | 1 |
| `edge_property:email` | 0 | 1 |
| `node:string` | 1 | 2 |
| `property:email` | 0 | 1 |
| `property_constraint:email:required=false` | 0 | 2 |
| `property_edge:email:object->string` | 0 | 1 |
| `reference:object->string` | 1 | 2 |
| `reference_path:properties/email` | 0 | 1 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 32 / 47 = 0.6809

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 39 / 51 = 0.7647

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 68.09% of their combined unique features when feature presence is considered.

Weighted Jaccard is 76.47%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////