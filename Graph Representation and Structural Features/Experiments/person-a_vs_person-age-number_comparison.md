# JSON Schema Feature Comparison


## Schemas Compared
- Schema A: `person-a`
- Schema B: `person-age-number`

## Comparison Summary

| Metric | Result |
|---|---:|
| Features in A | 24 |
| Features in B | 23 |
| Shared features (intersection) | 19 |
| Total unique features (union) | 28 |
| Jaccard similarity | 0.6786 |
| Similarity percentage | 67.86% |

## Shared Features

- `additionalProperties:schema`
- `constraint:minLength=0`
- `edge:object->string`
- `edge:object->unspecified`
- `edge_property:age`
- `edge_property:name`
- `node:object`
- `node:string`
- `node:unspecified`
- `optional:age`
- `optional:name`
- `property:age`
- `property:name`
- `property_edge:name:object->string`
- `reference:object->string`
- `reference:object->unspecified`
- `relationship:additionalProperties`
- `relationship:extends`
- `root_reference:object`

## Features Only in Schema A

- `constraint:divisibleBy=1`
- `edge:object->integer`
- `node:integer`
- `property_edge:age:object->integer`
- `reference:object->integer`

## Features Only in Schema B

- `edge:object->number`
- `node:number`
- `property_edge:age:object->number`
- `reference:object->number`

## Formula

Jaccard Similarity = Intersection / Union

J(A, B) = 19 / 28 = 0.6786

## Result Interpretation

The schemas share 67.86% of their combined unique features.

////////////////////////////////////////////////////////////
/////////////// COMPARISON COMPLETED ///////////////////////
////////////////////////////////////////////////////////////