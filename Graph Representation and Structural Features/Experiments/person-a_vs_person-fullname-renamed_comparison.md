# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-a`
- Schema B: `person-fullname-renamed`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 24 |
| Features in B | 24 |
| Shared features (intersection) | 20 |
| Total unique features (union) | 28 |
| Jaccard similarity | 0.7143 |
| Similarity percentage | 71.43% |

## Shared Features

- `additionalProperties:schema`
- `constraint:divisibleBy=1`
- `constraint:minLength=0`
- `edge:object->integer`
- `edge:object->string`
- `edge:object->unspecified`
- `edge_property:age`
- `node:integer`
- `node:object`
- `node:string`
- `node:unspecified`
- `optional:age`
- `property:age`
- `property_edge:age:object->integer`
- `reference:object->integer`
- `reference:object->string`
- `reference:object->unspecified`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`

## Features Only in Schema A

- `edge_property:name`
- `optional:name`
- `property:name`
- `property_edge:name:object->string`

## Features Only in Schema B

- `edge_property:fullName`
- `optional:fullName`
- `property:fullName`
- `property_edge:fullName:object->string`

## Formula

Jaccard Similarity = Intersection / Union

J(A, B) = 20 / 28 = 0.7143

## Result Interpretation

The schemas share 71.43% of their combined unique features.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////