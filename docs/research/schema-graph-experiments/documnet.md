# JSON Schema Graph Experiments

## 1. Overview

These experiments investigate how changes to JSON Schemas affect their generated graph representations. Each pair of schemas is converted into a graph, and the outputs are compared to determine whether the graph preserves structural relationships when schemas are reordered, renamed, refactored, or changed semantically.

The experiments focus on:

- Node counts and types
- Edge counts and connectivity
- Edge paths
- Property names
- Constraints
- Root references


The main goal is to determine whether logically equivalent schemas produce identical or structurally similar graphs, and whether meaningful schema changes can be detected through graph comparison.

## 2. Comparison Methodology

Each pair of generated graphs is compared using the following features:

| Feature | Comparison |
| --- | --- |
| Node count and types | Check whether both graphs contain the same number and types of nodes. |
| Edge count and connectivity | Compare the number of edges and their source and target nodes. |
| Edge paths | Check whether the paths describing relationships match exactly. |
| Property names | Identify renamed, reordered, added, or removed properties. |
| Constraints | Compare validation rules such as `minLength`, `minItems`, and numeric constraints. |
| Root references | Compare root references separately from ordinary graph edges. |
| Overall structural similarity | Determine whether the graphs are identical, structurally equivalent, or meaningfully different. |

## 3. Schema Graph Comparison Tests

### Test 1: Renamed Schema

**Change:** The schema property is renamed.

| Comparison | Result |
| --- | --- |
| Number of nodes | 4 in both schemas |
| Node types | Identical |
| Number of edges | 3 in both schemas |
| Edge connectivity | Identical |
| Exact edge paths | 3 of 4 relationships match, including the root reference |
| Constraints | Identical |

**Observation:** Renaming the property preserves the overall graph structure, but the renamed property changes its associated path. The other relationships remain unchanged.

### Test 2: Reordered Schema

**Change:** The order of properties in the schema is changed.

| Comparison | Result |
| --- | --- |
| Number of nodes | 4 in both schemas |
| Node types | Identical |
| Number of edges | 3 in both schemas |
| Edge connectivity | Identical |
| Exact edge paths | 4 of 4 relationships match, including the root reference |
| Constraints | Identical |

**Observation:** Reordering the properties does not change the graph relationships or constraints in this experiment. Differences in property ordering or edge-array ordering alone do not necessarily indicate structural changes.

### Test 3: Data Type Changed

**Change:** The `name` property changes from string to integer.

| Comparison | Result |
| --- | --- |
| Number of nodes | Original: 4; changed: 3 |
| Node types | Different: the string node is removed |
| Number of edges | 3 in both schemas |
| Edge connectivity | Different: `name` now connects to node 2 instead of node 3 |
| Exact edge paths | 3 of 4 relationships match, including the root reference |
| Constraints | Different: `minLength: 0` is removed; integer constraint `divisibleBy: 1` remains |

**Observation:** Changing the data type removes the separate string node and changes the target of the `name` relationship. The constraint associated with the string type is no longer present. Matching path strings do not necessarily mean connectivity is unchanged.

### Test 4: Constraint Changed

**Change:** The string constraint `minLength` changes from 0 to 5.

| Comparison | Result |
| --- | --- |
| Number of nodes | 4 in both schemas |
| Node types | Identical |
| Number of edges | 3 in both schemas |
| Edge connectivity | Identical |
| Exact edge paths | 4 of 4 relationships match, including the root reference |
| Constraints | Different: `minLength` changes from 0 to 5 |

**Observation:** The graph topology remains unchanged, but the validation rule changes. Structural equality alone is therefore insufficient to establish semantic equivalence.

### Test 5: Different `$ref` Names and Definition Indexes

**Change:** The definition names and reference indexes differ between the schemas.

| Comparison | Result |
| --- | --- |
| Number of nodes | 4 in both schemas |
| Node types | Identical |
| Number of edges | 3 in both schemas |
| Edge connectivity | Identical |
| Exact edge paths | 4 of 4 relationships match, including the root reference |
| Constraints | Identical |

**Observation:** The generated graphs are identical for the compared features in this experiment, despite differences in definition names and reference indexes. This result applies to these schemas and does not establish that all reference renaming will preserve graph output.

### Test 6: Unrelated Schema

**Change:** The original object schema is compared with an unrelated array schema containing boolean items and `minItems: 3`.

| Comparison | Result |
| --- | --- |
| Number of nodes | Original: 4; unrelated: 2 |
| Node types | Different: object, integer, string, unspecified versus array, unspecified |
| Number of edges | Original: 3; unrelated: 1 |
| Edge connectivity | Different |
| Exact edge paths | The root-reference path `extends/0` is shared; ordinary edge paths differ |
| Constraints | Different: the original has `divisibleBy` and `minLength`; the unrelated schema has `minItems: 3`, `uniqueItems: false`, and boolean enum values |

**Observation:** The graphs differ in node types, node and edge counts, connectivity, and constraints. The shared root-reference path is a common graph convention and does not imply meaningful structural similarity.

### Test 7: Nested vs. Less-Nested Schema

**Change:** An inline nested object is compared with a schema that references an object definition using `$ref`.

| Comparison | Result |
| --- | --- |
| Number of nodes | 4 in both schemas |
| Node types | Identical |
| Number of edges | 5 in both schemas |
| Edge connectivity | Identical |
| Exact edge paths | 4 of 5 edge paths match exactly |
| Constraints | Identical |

**Observation:** Both schemas produce the same node types and connectivity, but one edge path differs because the nested object is represented differently. Four matching paths out of five describe path agreement only, not a complete graph-similarity percentage.

**Overall finding:** Graph comparisons should assess node types, connectivity, exact paths, and constraints separately. A matching topology does not guarantee semantic equivalence, and a path difference does not always imply a connectivity difference.

## 4. Cross-Test Analysis

### 4.1 Structural Changes vs. Semantic Changes

Structural changes affect the graph representation, such as the number of nodes, the number of edges, or which nodes are connected. Semantic changes affect the meaning or validation behavior of the schema, such as changing a property's type or modifying a constraint.

A schema change may affect both categories, or only one. For example, changing `minLength` from 0 to 5 changes validation behavior without changing the graph topology in the observed experiment. Changing a property's type can affect both the graph structure and validation constraints.

### 4.2 Property Names and Ordering

Renaming a property can change its associated edge path or property label while preserving connectivity. Reordering properties can leave graph relationships unchanged, even if the schema text or serialized edge order differs. These cases show why property labels and ordering should be analyzed separately from topology.

### 4.3 Data Types and Constraints

A data type change can alter the set of node types, remove a node, and redirect an edge. Type-specific constraints may also disappear or change. By contrast, changing only a constraint may leave node and edge structure unchanged. A graph comparison that checks topology alone may therefore miss meaningful schema changes.

### 4.4 References and Nesting

Changing definition names or reference indexes may preserve the generated graph in a particular case. Similarly, replacing an inline nested object with a `$ref` definition may preserve node counts and connectivity while changing one or more edge paths.

### 4.5 Comparing Unrelated Schemas

The unrelated-schema experiment produces different node types, counts, connectivity, and constraints. A shared root-reference path is not enough to conclude that the graphs are similar. Root references should be evaluated separately from ordinary property relationships.

## 5. Conclusion

The experiments demonstrate that JSON Schema graph comparison requires more than counting nodes and edges. Renaming or reordering properties may preserve most structural relationships, while type changes can affect nodes, connectivity, and constraints. Constraint changes may alter schema semantics without affecting topology, and reference or nesting changes may alter paths while preserving connectivity.

A reliable comparison should therefore evaluate graph structure, path representation, and schema constraints separately. This approach provides a clearer explanation of what changed and avoids treating structural similarity as proof of semantic equivalence.
