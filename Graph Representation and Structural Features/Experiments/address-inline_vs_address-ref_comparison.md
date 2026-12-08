# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `address-inline`
- Schema B: `address-ref`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 25 |
| Features in B | 23 |
| Shared features (intersection) | 22 |
| Total unique features (union) | 26 |
| Jaccard similarity | 0.8462 |
| Similarity percentage | 84.62% |

## Shared Features

- `additionalProperties:schema`
- `constraint:minLength=0`
- `edge:object->string`
- `edge:object->unspecified`
- `edge_property:address`
- `edge_property:city`
- `edge_property:street`
- `node:object`
- `node:string`
- `node:unspecified`
- `optional:city`
- `optional:street`
- `property:address`
- `property:city`
- `property:street`
- `property_edge:city:object->string`
- `property_edge:street:object->string`
- `reference:object->string`
- `reference:object->unspecified`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`

## Features Only in Schema A

- `edge:object->object`
- `property_edge:address:object->object`
- `reference:object->object`

## Features Only in Schema B

- `property_edge:address:object->unspecified`

## Formula

Jaccard Similarity = Intersection / Union

J(A, B) = 22 / 26 = 0.8462

## Result Interpretation

The schemas share 84.62% of their combined unique features.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////