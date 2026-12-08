# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-a`
- Schema B: `person-age-minimum-18`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 24 |
| Features in B | 25 |
| Shared features (intersection) | 24 |
| Total unique features (union) | 25 |
| Jaccard similarity | 0.9600 |
| Similarity percentage | 96.00% |

## Shared Features

- `additionalProperties:schema`
- `constraint:divisibleBy=1`
- `constraint:minLength=0`
- `edge:object->integer`
- `edge:object->string`
- `edge:object->unspecified`
- `edge_property:age`
- `edge_property:name`
- `node:integer`
- `node:object`
- `node:string`
- `node:unspecified`
- `optional:age`
- `optional:name`
- `property:age`
- `property:name`
- `property_edge:age:object->integer`
- `property_edge:name:object->string`
- `reference:object->integer`
- `reference:object->string`
- `reference:object->unspecified`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`

## Features Only in Schema A


## Features Only in Schema B

- `constraint:minimum=18`

## Formula

Jaccard Similarity = Intersection / Union

J(A, B) = 24 / 25 = 0.9600

## Result Interpretation

The schemas share 96.00% of their combined unique features.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////