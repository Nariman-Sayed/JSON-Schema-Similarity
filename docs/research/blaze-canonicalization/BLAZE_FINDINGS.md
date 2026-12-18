# Blaze automata transformation: findings (Phase 2, Menna)

Status: **preliminary**. Everything marked *observed* comes from running the tool and reading its output. Anything marked *inferred* is an interpretation that has not been confirmed in Blaze's source or by Juan.

## 1. Environment

| Item | Value |
|---|---|
| Blaze commit (initial exploration) | `a5a019aa49139e7cd21accd52ad2c65f66afff16` (Tue Oct 13 12:06:04 2026 -0300) |
| Tool used | `contrib/canonicalize` (built binary: `build/contrib/sourcemeta_blaze_contrib_canonicalize`) |
| Build | WSL Ubuntu 22.04, gcc-13 (gcc 11 and clang-18 + libc++ failed to build, see the earlier exploration notes) |

The initial exploration used the revision above. The 28 sample-schema
experiments in Section 4 used the separately pinned revision
`4ae44feca874fa8476f52fbbbb07dd787bf17d9f`, as recorded in
`BLAZE_COMMIT.txt`.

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

The following table records the output shapes observed in the
28 tested sample schemas using the rebuilt Blaze executable at
commit `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`.

| Draft | Tested samples | Observed output shape |
|---|---|---|
| Draft 3 | 01-basic through 20-prop-renamed (21 files, including 16a and 16b) | Numbered graph |
| Draft 4 | 21-draft04, 27-d04-shared-ref | Numbered graph |
| Draft 6 | 22-draft06 | Numbered graph |
| Draft 7 | 23-draft07 | Numbered graph |
| Draft 2019-09 | 24-draft2019-09 | Inline normalized schema |
| Draft 2020-12 | 25-draft2020-12, 26-d2020-shared-ref | Inline normalized schema |

All 28 tested canonicalization runs completed successfully.

In these samples, Drafts 3, 4, 6 and 7 produced numbered graph
outputs, while the tested Draft 2019-09 and 2020-12 examples
produced inline normalized outputs.

This is an observation about the tested samples, not a guarantee
that every schema using a given draft will have the same output
shape. The output representation should be recorded per schema,
rather than inferred from its draft version alone.

References and definitions may remain in their original named form
in inline outputs. Defaults and normalized keyword values can also
be made explicit by canonicalization.

## 5. Preliminary view on suitability for fingerprinting

The experiments suggest that Blaze canonicalization can provide
a useful basis for JSON Schema similarity and fingerprinting,
but the output representation must be handled carefully.

- **Graph outputs:** When Blaze produces numbered nodes and references,
  node content and labelled edges can be serialized separately.
  Node numbers should not be treated as stable identities.
- **Inline outputs:** Some schemas are returned as normalized inline
  schemas rather than numbered graphs. The serializer handles the
  tested inline and named-definition shapes by extracting nodes and
  representing references as explicit edges.
- **Output shape:** Graph versus inline output is input-dependent in
  the tested samples. It should not be inferred from the draft version
  alone.
- **Serialization:** The current serializer produces deterministic
  compact JSON strings for nodes and explicit reference edges.
  Its format is versioned (`1.0`).
- **SchemaStore evaluation:** Blaze canonicalization succeeded for
  924 of 1,036 unique schemas (89.2%). The remaining 112 schemas
  (10.8%) failed for documented reasons; see `SCHEMASTORE_REPORT.md`.

  The recorded output types were 837 graph outputs and 87 normalized
  outputs. The successful Draft 2019-09 and Draft 2020-12 results were
  normalized schemas, not numbered graph outputs. Therefore, successful
  canonicalization does not imply that a numbered graph is available
  for node-level hashing.

  The Blaze SchemaStore evaluation used the official
  `SchemaStore/schemastore` repository, branch `master`, at commit
  `5e3e9063eb6dc7aec2bbe2cbbf851533610af7b7` (2026-11-28),
  containing 1,036 JSON schemas.

  The earlier similarity-investigation inventory used the
  `MoaidHashem3/schemastore` fork at commit
  `53521afb84d347132bc1daffcf5d1dfba5f6957b` (2026-11-26),
  containing 1,033 JSON schemas. A direct comparison found three
  additional files in the official snapshot:
  `renovate-44.json`, `renovate-global-schema-44.json`, and
  `renovate-inherited-schema-44.json`. No files from the earlier
  snapshot were missing. This explains the difference in schema
  counts; see `SCHEMASTORE_REPORT.md` for the full comparison.

These results are preliminary evidence of usefulness, not proof that
canonical output or serialized nodes are a complete semantic
representation of every JSON Schema. Further similarity evaluation
and team decisions about edge labels and fingerprint construction
are still required.

## 6. Open questions

1. Juan: is `canonicalize` the automata transformation intended
   by the project, and are there other Blaze commands or APIs relevant
   to this task? The tested output shapes are now known to be
   input-dependent, but the terminology still needs confirmation.
2. Does the traversal sort keys at every level, or only some?
   This was inferred from experiments and has not been confirmed
   in the source.
3. Experiment 12 (`type: string` with a mixed `enum`) is handled
   differently from experiment 08; the cause is not understood.
4. Should property names and other edge labels be part of the
   similarity calculation? This needs a team decision.
5. How should unresolved external references be represented in
   downstream fingerprints? The current serializer preserves their
   original URI rather than resolving them.
6. Should nested named definitions be recursively extracted?
   The current serializer does not recursively extract them.
7. What similarity and fingerprinting approach should be evaluated
   next (for example, node-level hashing, MinHash, SimHash or LSH)?

## 7. How to reproduce

### Blaze canonicalization

Follow `BLAZE_BUILD.md` to prepare the tested Blaze build and
canonicalizer executable.

The tested revisions are recorded in `BLAZE_COMMIT.txt`.

From the folder containing `run_all.sh` and `schemas/`:

    export BLAZE=/path/to/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize
    bash run_all.sh

The script re-runs canonicalization on the sample schemas and
compares the output with the saved `*.canonical.json` files.
Expected final result when all outputs match:

    SAME=<n> DIFF=0

### Node serialization

Run the serializer on all canonicalized sample schemas:

    python3 serialize_nodes.py schemas/*.canonical.json > serialization-results.json

Validate the generated JSON:

    python3 -m json.tool serialization-results.json > /dev/null

The serializer supports the tested numbered graph, inline, and
inline-with-named-definitions output shapes. Its output format
is documented in `SERIALIZATION_FORMAT.md`.

## 8. Node serialization (`serialize_nodes.py`)

The serializer converts Blaze canonicalized JSON Schemas into a
versioned representation containing individual node strings and
explicit reference edges.

**Format version:** `1.0`

For each input schema, the output contains:

- `file`: the input canonicalized schema path.
- `format_version`: the serialization format version (`1.0`).
- `root`: the root node identifier.
- `nodes`: an object mapping node identifiers to deterministic,
  compact JSON strings.
- `edges`: an array of explicit reference relationships.

Each edge contains `from`, `relation`, and `to`. A `required`
field is also included when available.

References represented as edges are replaced by the marker
`<edge>` inside the serialized node strings. The actual relationship
is preserved in the `edges` array.

The serializer handles the tested Blaze output shapes:

- Numbered graph outputs.
- Inline schema outputs, using `0` as the root identifier.
- Inline outputs containing named definitions.

Shared and recursive references are represented explicitly as edges.
Unresolved external references are retained as their original URIs.

### Sample serialization results

The serializer was run on the 28 canonicalized sample schemas:

- Schemas processed: 28
- Serialized nodes: 113
- Reference edges: 105
- Schemas containing a self-reference: 1
- Schemas with shared reference targets: 12
- Serialization format version: `1.0`

The generated `serialization-results.json` passed JSON syntax
validation.

See `SERIALIZATION_FORMAT.md` for the complete output structure,
usage instructions, and current limitations.

Current limitations include unresolved external references and
nested named definitions that are not recursively extracted.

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
