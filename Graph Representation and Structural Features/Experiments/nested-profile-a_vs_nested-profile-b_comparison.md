# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `nested-profile-a`
- Schema B: `nested-profile-b`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 31 |
| Features in B | 30 |
| Shared features (intersection) | 30 |
| Total unique features (union) | 31 |
| Jaccard similarity | 0.9677 |
| Similarity percentage | 96.77% |

## Shared Features

- `additionalProperties:schema`
- `constraint:format=email`
- `constraint:minLength=0`
- `edge:object->object`
- `edge:object->string`
- `edge:object->unspecified`
- `edge_property:contact`
- `edge_property:displayName`
- `edge_property:email`
- `edge_property:profile`
- `node:object`
- `node:string`
- `node:unspecified`
- `optional:displayName`
- `optional:email`
- `optional:profile`
- `property:contact`
- `property:displayName`
- `property:email`
- `property:profile`
- `property_edge:contact:object->object`
- `property_edge:displayName:object->string`
- `property_edge:email:object->string`
- `property_edge:profile:object->object`
- `reference:object->object`
- `reference:object->string`
- `reference:object->unspecified`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`

## Features Only in Schema A

- `optional:contact`

## Features Only in Schema B


## Formula

Jaccard Similarity = Intersection / Union

J(A, B) = 30 / 31 = 0.9677

## Result Interpretation

The schemas share 96.77% of their combined unique features.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////