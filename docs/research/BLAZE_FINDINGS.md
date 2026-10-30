# Blaze automata transformation: findings (Phase 2, Menna)

Status: **preliminary**. Everything marked *observed* comes from running the tool and reading its output. Anything marked *inferred* is an interpretation that has not been confirmed in Blaze's source or by Juan.

## 1. Environment

| Item | Value |
|---|---|
| Blaze commit | `a5a019aa49139e7cd21accd52ad2c65f66afff16` (Tue Oct 13 12:06:04 2026 -0300) |
| Tool used | `contrib/canonicalize` (built binary: `build/contrib/sourcemeta_blaze_contrib_canonicalize`) |
| Build | WSL Ubuntu 22.04, gcc-13 (gcc 11 and clang-18 + libc++ failed to build, see the earlier exploration notes) |

**Which command is the "automata transformation"?** Not confirmed. A search for `automaton` / `automata` in `src/` and `contrib/` at this commit found no matches. Juan described the transformation as "a denormalised set of nodes (schemas) + edges (references)", which matches what `canonicalize` produces for Draft 3, so it is the working assumption. Question sent to Juan (see section 6).

## 2. What `canonicalize` does to a Draft 3 schema (observed)

The output is a flat graph stored under `definitions`:

- Every subschema becomes a **node**: an entry in `definitions` with a number (`"0"`, `"1"`, ...). Node `0` is the root.
- Every reference between nodes is an **edge**: a `{"$ref": "#/definitions/N"}`.
- Implicit defaults are written out explicitly (for example `required: false`, `minLength: 0`, `divisibleBy: 1`, `patternProperties: {}`, and `additionalProperties` pointing at the empty node).
- `required: true/false` stays on the **edge** (a wrapper `{"extends": [{"$ref": ...}], "required": ...}`), not inside the target node.
- Identical subschemas are merged into one node, so shared structure gives one node with several incoming edges.
- Node numbers follow a depth-first walk over alphabetically sorted keys (*inferred* from experiments 03 and 04, not confirmed in the source).
- Running `canonicalize` on its own output returns the same output byte for byte (idempotent, *observed* in the earlier exploration).

## 3. Experiments (Draft 3)

Experiments 01-16 are described in the earlier exploration notes. Experiments 17-20 were added in this phase. Each of 17-20 changes exactly one thing from `01-basic.json`.

| # | Change from 01 | Observed effect on the graph |
|---|---|---|
| 17 | `minimum` 0 → 18 | Only the `minimum` value inside the integer node differs. Same number of nodes and edges. |
| 18 | added property `email` (`type: string`) | One new edge `email` → the **same** string node as `name`, with `required: false`. No new node. |
| 19 | removed property `age` | Graph has 3 nodes instead of 4 (the integer node disappears). The string node is renumbered from 3 to 2. |
| 20 | `age` renamed to `years` | Node contents are unchanged. The integer and string nodes swap numbers (because `years` sorts after `name`). The only real change is the edge name. |

Consequences (*observed*): node numbers are not stable identities, so they must not be part of a fingerprint. Property names live on edges. A small semantic change touches only one node or one edge.

## 4. Other drafts (observed)

Schemas 21-25 are the same small schema (`name`, `age`, `required: ["name"]`) written for Draft 4, 6, 7, 2019-09 and 2020-12. Schemas 26 and 27 have two properties that share one `$ref` (2020-12 with `$defs`, Draft 4 with `definitions`).

- `canonicalize` ran without error on all five drafts.
- For Drafts 4 to 2020-12 the output is **a single normalised schema, not the numbered nodes + `$ref` graph** seen for Draft 3. Even with a shared `$ref` (26, 27), the `$ref` and the named definition (`#/$defs/address`, `#/definitions/address`) are kept as written.
- Defaults are still made explicit (`minLength: 0`, `patternProperties: {}`, `minProperties`, `multipleOf: 1` on integers).
- `required` is an array on the object, not a per-property flag.
- Differences between drafts in the output: `propertyNames: true` appears from Draft 6 onwards; `additionalProperties: true` appears for Drafts 4, 6, 7 but not for 2019-09 and 2020-12; `minProperties` was `1` when `required` had one element and `0` when it had none (*inferred*: derived from `required`).
- Keyword order in the output is the same across all these runs (*observed* on 21-27).

Not yet tested for Drafts 4+: `$ref` versus the same schema written inline (the Draft 3 experiments 05/06 showed these collapse to the same graph).

## 5. Preliminary view on suitability for fingerprinting

- **Draft 3:** the output can be treated as a graph. Changing property order does not change the graph; `$ref` and inline versions of the same structure give the same graph; small changes touch few nodes. A fingerprint should use node content and **labelled edges** (property name, `required`), not node numbers.
- **Draft 4 and later:** at this commit the tool does not produce the nodes + edges form for the cases tried. A node-level fingerprint for these drafts would need either a different Blaze command (open question for Juan) or our own flattening step.
- Whole-schema fingerprinting (Juan's suggested starting point) is possible for all drafts from the canonical text, but the text order of properties inside a node may follow the input order (to verify: `diff` the canonical outputs of 01 and 02). If so, tokens should be built from the graph, not from the raw text.

## 6. Open questions

1. Juan: is the nodes + edges form Draft 3 specific (or tied to certain schema shapes), is `canonicalize` the transformation meant by "automata", and is there a command that gives the graph for newer drafts? *(waiting for the answer)*
2. Does the traversal sort keys at every level, or only some? (from the exploration notes)
3. Experiment 12 (`type: string` with a mixed `enum`) is handled differently from 08 and the cause is not understood.
4. Should property names be part of the similarity (they are on edges)? Needs a team decision.
5. Node serialization for Eyad (Day 3 handoff): first version done for Draft 3 (`serialize_nodes.py`, see section 8). The output format (JSON with `root` and `nodes`) has not been agreed with Eyad yet. Drafts 4 and later have no node graph in the tests so far, so they are not covered.

## 7. How to reproduce

```bash
# from the folder that contains run_all.sh and schemas/
export BLAZE=/path/to/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
bash run_all.sh
```

The script re-runs the tool on every schema in `schemas/` and compares the result with the saved `*.canonical.json`. Expected last line when everything matches: `SAME=<n> DIFF=0`. The Blaze commit used is in `BLAZE_COMMIT.txt`.

Node serialization (Draft 3 graph form only):

```bash
python3 serialize_nodes.py schemas/01-basic.canonical.json
```

## 8. Node serialization (`serialize_nodes.py`)

Goal: turn each node into a string that does not contain node numbers, so it can be fed to MinHash/SimHash.

Rules (approach B: each edge carries the content of the node it points to):

- A bare `{"$ref": "#/definitions/N"}` is replaced by the serialized content of node N.
- A dict is written as `{key=value;key=value}` with keys sorted alphabetically, a list as `[a,b]`, a plain value as JSON.
- A node reached again while it is being serialized is written as `<cycle>`.
- Output per schema: `root` (the whole schema as one string) and `nodes` (one string per node, duplicates removed).
- Normalisation (*inferred* from experiments 05 and 06): a bare `$ref` directly under `properties` is treated as `{extends=[<ref>];required=false}`.

Observed results:

| Check | Result |
|---|---|
| 01 vs 02 (property order) | identical output (only the file name differs) |
| 05 vs 06 (`$ref` vs inline), **without** the normalisation | the node strings are identical but the root differs, only because Blaze writes the `$ref` property as a bare reference in 05 and as an `extends` wrapper with `required=false` in 06 |
| 05 vs 06, **with** the normalisation | identical output (only the file name differs), checked on the real files |

Limits: Draft 3 graph form only; the root string contains the whole schema, so it can be long for large schemas; the normalisation has not been checked for a `$ref` property that also carries `required: true` in the input (Draft 3 ignores keywords next to `$ref`, so the effect is unknown).

## Appendix: proposed labelled pairs for the shared dataset

These relationships were assigned **after** the experiments, so they are not blind hypotheses. They are proposals for Almoaid and the team to review.

| Pair | Difference | Proposed relationship |
|---|---|---|
| 01, 02 | property order | same meaning |
| 05, 06 | `$ref` versus inline | same meaning |
| 01, 17 | `minimum` 0 → 18 | similar |
| 01, 18 | property added | similar |
| 01, 19 | property removed | similar |
| 01, 20 | property renamed | similar |
| 16a, 16b | integer versus number | similar |
| 01, 09 | different structure | different |
