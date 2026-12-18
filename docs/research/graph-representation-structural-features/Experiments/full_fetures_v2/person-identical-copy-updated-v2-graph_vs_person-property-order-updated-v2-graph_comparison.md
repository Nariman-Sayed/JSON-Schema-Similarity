# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-identical-copy-updated-v2-graph`
- Schema B: `person-property-order-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 36 |
| Features in B | 36 |
| Shared features (intersection) | 36 |
| Total unique features (union) | 36 |
| Jaccard similarity | 1.0000 |
| Jaccard similarity percentage | 100.00% |
| Weighted shared count (sum of minimums) | 39 |
| Weighted total count (sum of maximums) | 39 |
| Weighted Jaccard similarity | 1.0000 |
| Weighted Jaccard percentage | 100.00% |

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
- `edge_path:properties/name:object->string`
- `edge_property:age`
- `edge_property:name`
- `node:integer`
- `node:object`
- `node:string`
- `node:unspecified count=2`
- `property:age`
- `property:name`
- `property_constraint:age:required=false count=2`
- `property_constraint:name:required=false count=2`
- `property_edge:age:object->integer`
- `property_edge:name:object->string`
- `reference:object->integer`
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


## Features Only in Schema B


## Features with Different Counts

Both schemas have the same count for every feature.

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 36 / 36 = 1.0000

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 39 / 39 = 1.0000

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

Both schemas have identical feature sets.

Weighted Jaccard is 100.00%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////