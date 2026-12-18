# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `address-inline-updated-v2-graph`
- Schema B: `address-ref-updated-v2-graph`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 40 |
| Features in B | 39 |
| Shared features (intersection) | 39 |
| Total unique features (union) | 40 |
| Jaccard similarity | 0.9750 |
| Jaccard similarity percentage | 97.50% |
| Weighted shared count (sum of minimums) | 52 |
| Weighted total count (sum of maximums) | 54 |
| Weighted Jaccard similarity | 0.9630 |
| Weighted Jaccard percentage | 96.30% |

## Shared Features

- `additionalProperties:reference count=2`
- `additionalProperties:schema count=2`
- `constraint:minLength=0`
- `edge:object->object`
- `edge:object->string count=2`
- `edge:object->unspecified count=2`
- `edge:unspecified->object`
- `edge_path:additionalProperties:object->unspecified count=2`
- `edge_path:extends/0:unspecified->object`
- `edge_path:properties/address:object->object`
- `edge_path:properties/city:object->string`
- `edge_path:properties/street:object->string`
- `edge_property:address`
- `edge_property:city`
- `edge_property:street`
- `node:object count=2`
- `node:string`
- `node:unspecified count=2`
- `property:address`
- `property:city`
- `property:street`
- `property_constraint:city:required=false count=2`
- `property_constraint:street:required=false count=2`
- `property_edge:address:object->object`
- `property_edge:city:object->string`
- `property_edge:street:object->string`
- `reference:object->object`
- `reference:object->string count=2`
- `reference:object->unspecified count=2`
- `reference:unspecified->object`
- `reference_path:additionalProperties count=2`
- `reference_path:extends/0`
- `reference_path:properties/address`
- `reference_path:properties/city`
- `reference_path:properties/street`
- `relationship:additionalProperties count=2`
- `relationship:extends`
- `root_reference:object`
- `root_reference_path:extends/0`

## Features Only in Schema A

- `property_constraint:address:required=["street"] count=2`

## Features Only in Schema B


## Features with Different Counts

| Feature | Schema A count | Schema B count |
|---|---:|---:|
| `property_constraint:address:required=["street"]` | 2 | 0 |

## Formulas

**Ordinary Jaccard Similarity**

J(A, B) = Intersection / Union

J(A, B) = 39 / 40 = 0.9750

**Weighted Jaccard Similarity**

Weighted J(A, B) = Sum of minimum counts / Sum of maximum counts

Weighted J(A, B) = 52 / 54 = 0.9630

For each feature, the minimum of the two counts contributes to the shared amount, while the maximum contributes to the total amount.

## Result Interpretation

The schemas share 97.50% of their combined unique features when feature presence is considered.

Weighted Jaccard is 96.30%. It also considers how many times each feature occurs.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////