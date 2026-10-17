# JSON Schema Similarity

## 1. Purpose

The goal of this investigation is to explore simple ways to calculate a similarity percentage between two JSON Schemas.

This prototype investigates whether schema similarity can be estimated by comparing:
- Structural nodes
- Relationships (edges) between parts of a schema
- Validation constraints and required fields

I used JavaScript as the prototype implementation to test the ideas.
code is available if requested.

## 2. Method overview

The prototype extracts feature sets from each schema and compares the sets using Jaccard similarity.

### 2.1 Jaccard similarity

For sets \(A\) and \(B\), Jaccard similarity is:


$$
J(A,B) = \frac{|A \cap B|}{|A \cup B|}
$$

- The intersection contains features present in both schemas.
- The union contains every distinct feature present in either schema.
- The result is between 0 and 1, or 0% and 100%.

The prototype currently treats two empty sets as having 100% Jaccard similarity. For the final scoring method, it applies a special rule to the constraint component when both schemas have no constraints; see Section 6.3.

### 2.2 Features

The feature extractor records:
- **Nodes:** schema locations and their types, such as `node:$.name:string`.
- **Property nodes:** property paths, such as `property:$.name`.
- **Edges:** relationships between schema locations and their types.
- **Property edges:** relationships between an object location and a property path.
- **Array item features:** relationships involving `items`.
- **Definition features:** relationships involving `$defs` and `definitions`.
- **Constraint features:** selected validation keywords and their exact values.
- **Required features:** each required property name at its schema location.

The extractor is simplified. It does not implement the full JSON Schema specification it just for early discovery and reseach
### 2.3 Tests Data
here is the test data i use during investigation
i used a base schema and a list of test schemas

```javescript
const base = {
  type: "object",
  properties: {
    name: { type: "string" },
    age: { type: "integer" }
  }
};

const tests = [
  {
    name: "Identical schemas",
    schema: structuredClone(base),
    expected: "100%"
  },
  {
    name: "Property order changed",
    schema: {
      type: "object",
      properties: {
        age: { type: "integer" },
        name: { type: "string" }
      }
    },
    expected: "100%"
  },
  {
    name: "One property added",
    schema: {
      type: "object",
      properties: {
        name: { type: "string" },
        age: { type: "integer" },
        email: { type: "string" }
      }
    },
    expected: "High"
  },
  {
    name: "Type changed",
    schema: {
      type: "object",
      properties: {
        name: { type: "string" },
        age: { type: "string" }
      }
    },
    expected: "Lower"
  },
  {
    name: "Unrelated schema",
    schema: {
      type: "array",
      items: { type: "boolean" }
    },
    expected: "Low"
  },
{
  name: "Property renamed",
  schema: {
    type: "object",
    properties: {
      fullName: { type: "string" },
      age: { type: "integer" }
    }
  },
  expected: "Depends on whether names matter"
},
{
  name: "Nested object added",
  schema: {
    type: "object",
    properties: {
      name: { type: "string" },
      age: { type: "integer" },
      address: {
        type: "object",
        properties: {
          city: { type: "string" }
        }
      }
    }
  },
  expected: "High to medium"
},
{
  name: "Constraint changed",
  schema: {
    type: "object",
    properties: {
      name: { type: "string", minLength: 2 },
      age: { type: "integer" }
    }
  },
  expected: "High structurally"
},
{
  name: "Required field added",
  schema: {
    type: "object",
    properties: {
      name: { type: "string" },
      age: { type: "integer" }
    },
    required: ["name"]
  },
  expected: "High structurally"
}

];

```



## 3. Baseline 1 : Node and edge similarity

The first baseline compared:
- Node similarity: 60% of the score
- Edge similarity: 40% of the score

Formula:

\[
S = 0.6N + 0.4E
\]

where \(N\) is node similarity and \(E\) is edge similarity, each expressed from 0 to 1.

### Results

| Test | Node similarity | Edge similarity | Overall similarity |
|---|---:|---:|---:|
| Identical schemas | 100% | 100% | 100% |
| Property order changed | 100% | 100% | 100% |
| One property added | 71.43% | 100% | 82.86% |
| Type changed | 66.67% | 50% | 60.00% |
| Unrelated schema | 0% | 0% | 0% |
| Property renamed | 42.86% | 100% | 65.71% |
| Nested object added | 55.56% | 66.67% | 60.00% |
| Constraint changed | 100% | 100% | 100% |
| Required field added | 100% | 100% | 100% |

### Observations

- Identical schemas and schemas with reordered properties scored 100%.
- An unrelated schema scored 0%.
- Adding a property reduced node similarity, but edge similarity stayed at 100%. The original edge representation only captured type relationships, so it did not distinguish which property connected to a type.
- Constraint changes and required-field changes were not detected because they were not extracted.

## 4. Baseline 2 : More explicit property relationships

The second baseline expanded the representation to include property paths and property edges It also added explicit features for array items and definitions.

The weights remained:
- Nodes: 60%
- Edges: 40%

Formula:

\[
S = 0.6N + 0.4E
\]

### Results

| Test | Node similarity | Edge similarity | Overall similarity |
|---|---:|---:|---:|
| Identical schemas | 100% | 100% | 100% |
| Property order changed | 100% | 100% | 100% |
| One property added | 71.43% | 66.67% | 69.52% |
| Type changed | 66.67% | 60.00% | 64.00% |
| Unrelated schema | 0% | 0% | 0% |
| Property renamed | 42.86% | 33.33% | 39.05% |
| Nested object added | 55.56% | 50.00% | 53.33% |
| Constraint changed | 100% | 100% | 100% |
| Required field added | 100% | 100% | 100% |

### Observations

- Adding a property now reduced both node and edge similarity.
- Renaming a property caused a larger score reduction because the path and property relationship changed.
- The approach still could not detect constraint or required field changes.
- These results show that the feature representation affects the score even when the formula stays the same

## 5. Baseline 3 : Nodes, edges, and constraints

The third baseline adds constraint features to the representation.

The extractor records selected keywords:
- `minLength`, `maxLength`
- `minimum`, `maximum`
- `exclusiveMinimum`, `exclusiveMaximum`
- `minItems`, `maxItems`
- `minProperties`, `maxProperties`
- `pattern`, `format`
- `enum`, `const`

It also records each entry in a schema's `required` array.

### 5.1 Scoring formula

When both schemas have at least one extracted constraint feature, the formula is:

\[
S = 0.5N + 0.3E + 0.2C
\]

where:
- \(N\) = node similarity
- \(E\) = edge similarity
- \(C\) = constraint similarity

The weights are just a preliminary design choice which can be experimented with  later

### 5.2 Results

| Test | Node similarity | Edge similarity | Constraint similarity | Overall similarity |
|---|---:|---:|---:|---:|
| Identical schemas | 100% | 100% | 0% | 100% |
| Property order changed | 100% | 100% | 0% | 100% |
| One property added | 71.43% | 66.67% | 0% | 69.64% |
| Type changed | 66.67% | 60.00% | 0% | 64.17% |
| Unrelated schema | 0% | 0% | 0% | 0% |
| Property renamed | 42.86% | 33.33% | 0% | 39.29% |
| Nested object added | 55.56% | 50.00% | 0% | 53.47% |
| Constraint changed | 100% | 100% | 0% | 80.00% |
| Required field added | 100% | 100% | 0% | 80.00% |

**Important:** The constraint similarity is 0% for these tests because the schemas without constraints are assigned a zero constraint component, while the constraint change and required field tests have no exact constraint features in common. The overall score uses a special weight redistribution when both schemas have no constraints.

### 5.3 Empty constraint sets

If both schemas have no extracted constraints, assigning 100% to the constraint component would incorrectly give unrelated schemas a positive score just because neither has constraints.

The current implementation sets `constraintSimilarity` to 0 when both constraint sets are empty then redistributes the structural weights proportionally:

$$
S = \frac{0.5}{0.8}N + \frac{0.3}{0.8}E
$$

This keeps the structural score at 100% for identical schemas and 0% for unrelated schemas. When constraints are present, the normal threecomponent formula is used.


### Observations

- The constraint component detects changes to constraints and required fields, reducing their overall score from 100% to 80% when the structure otherwise matches.
- The current constraint representation stores the keyword and exact value together. For example, `minLength: 2` and `minLength: 3` are different features, so they have no exact overlap.
- This means the current method does not distinguish a small change in a constraint value from a very large one.
- Constraint extraction is limited to the listed keywords and does not cover every JSON Schema validation rule.


## 6. What works well

- **Order independence:** changing the order in which properties are written does not affect the score.
- **Basic structural changes:** added properties, type changes, renames, and nested objects affect the score.
- **Unrelated examples:** the controlled unrelated pair scores 0%.
- **Validation rule changes:** the third baseline records selected constraints and required fields.


## 7. Limitations and failure cases

### 7.1 Property names strongly affect the result

The current representation uses paths such as `$.firstName`. Renaming a property changes those features even if the intended meaning might be similar. For example, `firstName` and `first_name` may refer to the same concept in some systems, but the approach treats them as different.

Whether property names should matter strongly is a project decision that needs to be clarified later with rest of the team

### 7.2 Exact constraint values

`minLength: 2` and `minLength: 3` are treated as completely different constraint features. A more advanced approach could compare keywords and values separately.

### 7.3 Limited JSON Schema coverage

The extractor does not fully handle:
- `$ref` resolution
- `allOf`, `anyOf`, and `oneOf`
- `not`, conditional schemas, and all validation keywords
- Every valid form of `type` or schema composition
- Semantic equivalence between different but logically equivalent schemas

### 7.4 Paths and definition locations

Definitions that are equivalent but located under different names or paths may receive different feature labels. `$ref` indexes and locations are not resolved or normalized.

### 7.5 Weights are not optimized

The weights (60/40 for the first two baselines and 50/30/20 for the third) were selected as initial experiments. They have not been calibrated against other peoples judgments or a dataset

### 7.6 A similarity percentage is not equivalence

A high similarity score does not mean two schemas accept exactly the same JSON values. A low score does not necessarily mean the schemas are semantically unrelated. Similarity is an estimate based on the chosen features and weights.

## 8. Preliminary recommendation

For a simple explainable baseline, **Baseline 2** is preferable to Baseline 1 because it represents property relationships more explicitly and reacts to added or renamed properties.

**Baseline 3** is the more informative candidate when selected validation constraints matter, because it can detect changes that structural only baselines miss. 
but it needs more work and improvements


## 9. Open questions

- Should renaming a property cause a large similarity penalty?
- Should two schemas with different constraint values receive partial constraint similarity?
- How should absent constraints be handled in the score: zero contribution, neutral contribution, or weight normalization?
- Should node, edge, and constraint weights be fixed or learned from labeled examples? or how to choose the weights?
- How should `$ref` references and definition paths be normalized?


## 10. Reproducing the experiments

For research and simplicity I made this prototype as a Nodejs script with no external package required for the similarity code.
The test script prints the similarity components and overall score for the nine controlled cases.
The code is available if requested or needed


