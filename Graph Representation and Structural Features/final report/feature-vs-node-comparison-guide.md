# Whole-Schema Features vs. Node-Level Features

## Purpose and recommendation

The generated experiments use two complementary ways to compare JSON Schemas:

1. **Whole-schema feature comparison** gives one similarity score for the union of all distinct features found anywhere in each schema.
2. **Node-level comparison** compares the feature sets attached to individual graph nodes, matches nodes, and averages their scores.

Use the **whole-schema score as the headline measure** when the question is, “How similar are these schemas overall?” Use the **node-level report to explain where the differences occur**, including unmatched nodes. For a useful assessment, read both together: neither score alone proves that two schemas accept the same data or behave equivalently.

## How the generated comparison works

The pipeline represented by the generated files is:

1. Canonicalized schema JSON is represented as a graph: definitions become nodes, references become edges, and references from the schema root are recorded separately.
2. The graph is converted into either a whole-schema token set or per-node feature sets.
3. Each comparison method computes similarity from those generated feature sets.

### Whole-schema feature method

The whole-schema method treats each schema as a **set of unique feature tokens**. It compares the sets with Jaccard similarity:

`similarity = shared features / all unique features in either schema`

In set notation, this is `|A intersection B| / |A union B|`. Repeated occurrences of the same feature do not increase its weight.

The generated tokens cover:

- Node types, such as `node:object` and `node:string`.
- Property names and required/optional status.
- Pattern-property names.
- Constraints, such as `constraint:minimum=18`.
- `additionalProperties` behavior.
- Edge types, property-associated edges, and relationship kinds.
- Reference source/target types and root-reference types.

The comparison report lists the shared and schema-specific tokens, so the score can be traced to concrete feature differences.

### Node-level feature method

The node-level method first builds a feature set for each graph node. A node's features include its type, constraints, property names, optional properties, `additionalProperties` status, outgoing edge/relationship features, and root-reference status.

It then:

1. Computes Jaccard similarity for every possible node pair.
2. Sorts candidate pairs from highest score to lowest and greedily assigns one-to-one matches.
3. Treats unmatched nodes as zero similarity and divides the matched-score total by the larger node count:

`node-level similarity = sum of matched-pair scores / max(node count A, node count B)`

This method retains node grouping and reports individual matched scores and unmatched nodes. The greedy assignment is a practical matching rule, not a guarantee of the globally optimal assignment for every possible graph.

## Side-by-side results

| Schema comparison | Whole-schema score | Node-level score | What the node report adds |
|---|---:|---:|---|
| `person-a` vs. `person-property-order` | 100.00% | 100.00% | All four nodes match exactly. |
| `person-a` vs. `person-identical-copy` | 100.00% | 100.00% | All four nodes match exactly. |
| `person-a` vs. `person-age-minimum-18` | 96.00% | 91.67% | The integer node is 66.67%; the other three nodes are exact matches. |
| `nested-profile-a` vs. `nested-profile-b` | 96.77% | 98.89% | Six nodes match; one object node is 93.33%. |
| `address-inline` vs. `address-ref` | 84.62% | 90.91% | The root object is 63.64%; the other three nodes match exactly. |
| `person-a` vs. `person-email-added` | 82.76% | 76.00% | One new string node is unmatched; the root object scores 80.00%. |
| `person-a` vs. `person-fullname-renamed` | 71.43% | 90.00% | Three nodes match exactly; the root object scores 60.00%. |
| `person-a` vs. `person-age-number` | 67.86% | 69.44% | The integer/number node pair scores 0%; the root object scores 77.78%. |
| `person-a` vs. `person-age-removed` | 66.67% | 67.19% | One integer node is unmatched; the root object scores 68.75%. |

These are the values in the generated reports, not a recomputation from the original schemas.

## Why the scores differ

The methods measure different things and do not have to produce the same score:

- **Whole-schema tokens flatten location.** They indicate that a feature occurs somewhere, but do not retain which node owns it. This makes the score useful for overall feature inventory, but a change on one important node can be diluted by many unchanged features elsewhere.
- **Node-level scores preserve grouping.** A property or constraint change affects the node where it occurs, and a new or removed node is visible as unmatched. However, the final score depends on the number of nodes and on the greedy matching.
- **The feature vocabularies are not identical.** The whole-schema extractor includes, for example, explicit required-property and pattern-property tokens and typed reference tokens. The node-level extractor does not include those same tokens in the same form. Therefore, the two percentages are related indicators, not interchangeable calculations over identical inputs.
- **A high score is not semantic equivalence.** These representations compare extracted structural features. They do not execute JSON Schema validation or prove that the sets of accepted instances are equal.

The `person-a` vs. `person-fullname-renamed` results illustrate the distinction: the whole-schema score is 71.43%, while the node-level score is 90.00% because the three non-root nodes match exactly and the root node is scored separately. The whole-schema result gives more prominence to the changed property-name tokens in its global feature inventory.

## Which method is better?

| Need | Better fit | Reason |
|---|---|---|
| One compact, schema-wide feature-similarity score | Whole-schema | Direct Jaccard comparison of the complete unique-token inventories. |
| Identify changed or newly added/removed graph nodes | Node-level | Shows node pairings, local scores, and unmatched nodes. |
| Explain why two schemas differ | Both | The whole-schema report exposes token differences; the node report gives structural location. |
| Establish JSON Schema behavioral equivalence | Neither | A separate semantic validation/equivalence analysis would be required. |

**Recommended reporting practice:** state the whole-schema Jaccard score first, then use the node-level matches and unmatched-node list to explain its structural context. Do not rank schemas as “better” or “worse” from similarity alone; similarity measures closeness to the comparison schema, not quality or correctness.

## Supporting generated reports and implementation

The aggregate whole-schema results are summarized in [overall-feature-comparison-report.md](./overall-feature-comparison-report.md). The detailed whole-schema report for the email-added example is [person-a_vs_person-email-added_comparison.md](./person-a_vs_person-email-added_comparison.md), and its node-level details are in [person-a_vs_person-email-added_node_comparison.md](./person-a_vs_person-email-added_node_comparison.md).

The reports are generated from the feature extraction and comparison scripts: [extract_graph.py](../extract_graph.py), [extract_features.py](../extract_features.py), [extract_node_features.py](../extract_node_features.py), and [combarison.py](../combarison.py). The node comparison logic is in [compare_node_features.py](../compare_node_features.py).
