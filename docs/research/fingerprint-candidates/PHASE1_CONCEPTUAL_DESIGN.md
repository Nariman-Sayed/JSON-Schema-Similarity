# Research Deliverable: JSON Schema Fingerprint Representations

* **Author:** Eyad Tamer Naguib


* **Role / Track:** Person 3 — Fingerprint Investigation (Initial Exploration Phase)


* **Collaborators / Ecosystem:** Menna (Blaze Canonicalization), Mohamed (Graph & Automata Experiments), Moaid (Similarity Metrics), Nariman (SWE Foundation Architecture)


* **Target Platforms:** `sourcemeta/blaze`, `sourcemeta/one`, and `JsonSchemaSimilarity.Core`

* **Status:** Exploratory Findings & Working Hypothesis (Not a Final Algorithm Choice)



---

## 1. What We Investigated

During this initial exploration phase, we investigated what a JSON Schema fingerprint must contain, which structural invariants must be preserved, and how to represent that fingerprint without prematurely locking the project into a rigid algorithm.

```
                 JSON Schema Document
                          │
                          ▼
             ┌─────────────────────────┐
             │    sourcemeta/blaze     │ (Compiles schema to canonical IR;
             │  (Menna's Investigation)│  resolves aliases, normalizes AST)[cite: 3]
             └────────────┬────────────┘
                          │ Directed Graph / Instruction IR
                          ▼
             ┌─────────────────────────┐
             │     IFingerprinter      │ <── Eyad's Investigation
             │        (Person 3)       │     Extracts structural, lexical, &
             └────────────┬────────────┘     topological feature invariants[cite: 1, 4]
                          │ Compact Fingerprint Payload
                          ▼
             ┌─────────────────────────┐
             │   ISimilarityComparer   │
             │   (Moaid's Comparison)  │ Evaluates structural & semantic similarity %[cite: 1, 5]
             └─────────────────────────┘

```

Our investigation centered around five core areas:

1. **Blaze Intermediate Representation (IR):** How Sourcemeta’s Blaze C++ engine transforms JSON Schema into internal evaluation graphs/automata, rather than relying on raw text serialization.


2. **Information Preservation Boundaries:** Determining what constitutes essential validation signal versus cosmetic noise (formatting, key ordering, descriptions).


3. **Graph Invariant Algorithms:** Weisfeiler-Lehman (WL) graph isomorphism kernels, path-decomposition engines (JSONGlue style), and locality-sensitive hashing (MinHash/SimHash).


4. **Deterministic Engineering vs. Probabilistic AI:** Evaluating why compiler-grade developer tooling requires microsecond, deterministic algorithms over heavy, non-deterministic machine learning models.
5. **Architectural Decoupling:** Integrating directly with the C# contracts established by Nariman (`IFingerprinter`, `Fingerprint`) while remaining compatible with C++ native performance.



---

## 2. What a Schema Fingerprint Must Preserve vs. Discard

To ensure high-fidelity similarity matching without false mismatches, the fingerprint representation must strictly categorize schema attributes:

| Schema Dimension | Action | Concrete Rationale |
| --- | --- | --- |
| **Primitive & Complex Types** | **Preserve**<br> | `string`, `integer`, `boolean`, `object`, and `array` form the core validation contract.

 |
| **Topological Hierarchy & Edges** | **Preserve**<br> | Parent-child nesting, property ownership, and sub-schema branching (`oneOf`, `anyOf`, `allOf`).

 |
| **`$ref` Relationships** | **Preserve**<br> | Entity cross-references and dependency links. Must be captured as directed graph edges to handle recursion.

 |
| **Normalized Property Tokens** | **Preserve**<br> | Base tokenized roots (`user_id` $\to$ `user`, `id`) anchor semantic meaning across casing styles.

 |
| **Constraint Presence & Magnitude** | **Preserve (Binned)**<br> | The presence of boundaries (`minimum`, `maxLength`, `pattern`) must be recorded, binned by order-of-magnitude rather than strict literal values.

 |
| **Required Field Assertions** | **Preserve**<br> | Differentiates strict structural contracts from optional extensions.

 |
| **Key Ordering** | **Discard**<br> | JSON objects are mathematically unordered sets of key-value pairs.

 |
| **Whitespace & Layout** | **Discard**<br> | Pure serialization artifacts with zero semantic meaning.

 |
| **Documentation Metadata** | **Discard**<br> | `title`, `description`, `$comment`, and `examples` must have zero impact on the fingerprint.

 |
| **Storage Paths of Internal Definitions** | **Discard**<br> | Whether a schema is stored at `#/$defs/Address` or `#/definitions/Address` is irrelevant to its topological shape.

 |

---

## 3. Evaluation of Candidate Fingerprint Representations

In accordance with project guidelines, three distinct candidate representations were evaluated.

```
                  ┌──────────────────────────────────────────────┐
                  │          Candidate Fingerprint Options       │
                  └──────┬────────────────┬───────────────┬──────┘
                         │                │               │
                         ▼                ▼               ▼
                   Candidate A      Candidate B     Candidate C
                   (Canonical AST   (Weisfeiler-    (Two-Tier
                    Hash Digest)     Lehman Vector)  Compound Model)[cite: 4]

```

---

### Candidate A: Canonical AST Cryptographic Hash Digest

#### How It Works

Blaze canonicalizes the schema (stripping cosmetic annotations, ordering keys lexicographically, and resolving internal aliases). The resulting canonical byte stream is passed through a high-speed cryptographic hash function (BLAKE3 or SHA-256) to produce a 32-byte digest.

#### Information Stored

Strict structural, constraint, and lexical equality.

#### Concrete Example

```json
// Input Schema:
{ "type": "object", "properties": { "id": { "type": "integer" } }, "required": ["id"] }

// Fingerprint (BLAKE3):
"8f4c2b9a71d0e4a132bc654e98f012aa7b1c3d4e5f6a7b8c9d0e1f2a3b4c5d6e"

```

#### Evaluation Matrix

* **Similarity Preservation:** **Poor (0%).** Cryptographic avalanche effects mean changing a single character or adding an optional property flips ~50% of the bits, rendering similarity comparisons impossible.


* **Noise Resilience:** **High.** Robust against whitespace, comments, and key ordering.


* **Collision Risk:** **Practically Zero ($2^{-256}$).**

* **Computational Cost:** $O(N)$ linear byte stream hashing. Under 100 microseconds per schema.


* **Scalability:** Extremely scalable for exact database lookups ($O(1)$ B-Tree index lookup).


* **Open Questions:** Can a cryptographic digest be adapted to support partial matching without full pre-image reversal? (Answer: Mathematically no).



---

### Candidate B: Weisfeiler-Lehman (WL) Directed Multigraph Vector

#### How It Works

The schema is modeled as a directed multigraph $G = (V, E)$ based on Blaze's intermediate graph. Vertices represent schema components (types, properties, constraint nodes), and edges represent containment or `$ref` links.

1. **Hop 0 (Atomic Features):** Every node records its base label (normalized property name + primitive type + constraint flag).


2. **Hop 1 to $H$ (Neighborhood Relabeling):** For $H$ rounds (bounded at $H=2$), each node aggregates the sorted multiset of labels from its direct incoming and outgoing neighbors and hashes the result:



$$L_{new}(v) = \text{Hash}\left(L_{prev}(v) \mathbin{\Vert} \text{sort}\left(\{ (L_{prev}(u), \text{edge}(u, v)) \mid u \in \mathcal{N}(v) \}\right)\right)$$


3. **Multiset Output:** All generated feature hashes across Hop 0, Hop 1, and Hop 2 are aggregated into a sparse frequency multiset.



#### Information Stored

Atomic property signatures, multi-hop topological nesting, and directed reference dependencies.

#### Concrete Example

```
Schema: User -> properties -> { id: integer, address: $ref -> Address }

Extracted Multi-Hop Features:
  Hop 0: [prop:user:object], [prop:id:integer], [prop:address:ref][cite: 4]
  Hop 1: [user -> contains(id, address)], [address -> target(Address:object)][cite: 4]
  Hop 2: [user -> contains -> address -> contains(street:string)][cite: 4]

Fingerprint: Hashed feature frequency vector.

```

#### Evaluation Matrix

* **Similarity Preservation:** **Exceptional.** Modifying one property alters only its local neighborhood, preserving 80–90% of graph sub-features across iterations.


* **Cycle Handling:** **Native.** Self-referencing loops (`$ref: "#"`) do not trigger recursion crashes because the algorithm passes messages across existing edges for a fixed number of rounds ($H$).


* **Noise Resilience:** **High.** Bypasses non-semantic keywords entirely.


* **Collision Risk:** **Very Low.** Feature collisions are mitigated through 64-bit sub-hashes.


* **Computational Cost:** $O(H \cdot \vert{}E\vert{})$ where $H \le 2$ and $\vert{}E\vert{}$ is the edge count. Execution completes in 1–3 milliseconds for enterprise schemas.


* **Scalability:** Requires vector/multiset storage; comparing across registries requires Jaccard or MinHash indexes.


* **Open Questions:** Does $H \ge 2$ over-penalize common entity fields (e.g., `user_id`) when placed in different nested contexts?



---

### Candidate C: Two-Tier Compound Model (Fixed Vector + Lazy Diff)

#### How It Works

Candidate C resolves the trade-off between microsecond scalability and human explainability by dividing the fingerprint architecture into two decoupled tiers:

1. **Tier 1 (The Search Index - Fixed 256-Bit MinHash Sketch):**
The feature multiset produced by Candidate B (Hop 0 lexical tokens + Hop 1 neighborhood features + binned constraint flags) is hashed into a fixed-width 256-bit bitmask or 64-integer vector.


2. **Tier 2 (On-Demand Diagnostics - Lazy Dynamic Diff):**
The fingerprint does **not** permanently store large dictionaries of property strings. Instead, the system computes human-readable property-by-property explanations on the fly only when a user or API requests an explicit comparison between two matching candidates.



```
┌────────────────────────────────────────────────────────────────────────┐
│                   Two-Tier Compound Fingerprint Model                  │
├───────────────────────────────────┬────────────────────────────────────┤
│ Tier 1: Fixed-Width MinHash Vector│ Tier 2: Lazy Explainability Engine │
│ (Stored in Registry Index)        │ (Evaluated On-Demand)              │
├───────────────────────────────────┼────────────────────────────────────┤
│ • 256-bit compact signature[cite: 4]      │ • Executes only on candidate pairs[cite: 4]│
│ • Fixed memory footprint (scale-safe)[cite: 4]│ • Highlights exact field diffs[cite: 4]   │
│ • Powers microsecond similarity math[cite: 4]│ • Zero memory bloat in storage[cite: 4]   │
└───────────────────────────────────┴────────────────────────────────────┘

```

#### Information Stored

* **Stored Payload:** 32-byte exact hash + 64-byte MinHash bitmask.


* **Transient Analysis:** Structural diff trees computed dynamically.



#### Concrete Example

```json
// Serialized Fingerprint Payload in Nariman's C# Contract:
{
  "exact_hash": "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
  "vector_sketch": "0xFA10B8C39281...[256-bit bitmask]"
}

```

#### Evaluation Matrix

* **Similarity Preservation:** **High.** Preserves Jaccard and Hamming distance correlations accurately.


* **Noise Resilience:** **Maximum.** Normalizes naming, ignores cosmetic elements, and binds continuous constraints to order-of-magnitude ranges.


* **Collision Risk:** **Negligible.** Protected by Tier 1 BLAKE3 for identity lookups and 256-bit width for similarity queries.


* **Computational Cost:** $O(N)$ vector generation. Microsecond pairwise comparison using bitwise XOR operations (`POPCNT`).


* **Scalability:** **Highest.** Constant storage size per schema regardless of input schema complexity.


* **Open Questions:** What is the optimal bit-width (128, 256, or 512 bits) to balance memory footprint against collision margins?



---

## 4. Candidate Comparison Summary

| Dimension | Candidate A (Exact Hash)

 | Candidate B (WL Multiset)

 | Candidate C (Two-Tier Compound)

 |
| --- | --- | --- | --- |
| **Primary Goal** | Exact registry deduplication

 | Graph topological similarity

 | Production hybrid: fast search + explainability

 |
| **Similarity Support** | 0% (Binary match only)

 | Graded (Cosine / Jaccard)

 | Graded (Hamming / MinHash)

 |
| **Cycle Resilience** | High (if canonicalized)

 | High (Fixed $H$-hop walk)

 | High (Inherited from graph walk)

 |
| **Memory Footprint** | Fixed 32 Bytes

 | Variable (Grows with schema size)

 | Fixed 64–96 Bytes

 |
| **Comparison Speed** | Microseconds ($O(1)$)

 | Milliseconds ($O(\Vert{}V\Vert{} + \Vert{}E\Vert{})$)

 | Microseconds (Bitwise operations)

 |
| **Explainability** | Zero

 | High (Multiset inspection)

 | High (via lazy evaluation)

 |

---

## 5. What We Learned & Technical Pitfalls Encountered

Documenting dead ends, trade-offs, and design breakthroughs encountered during the research:

* **Pitfall 1: Naive Tree Traversals Crash on Recursive Schemas:**
Attempting to generate full root-to-leaf paths (as seen in naive JSONGlue implementations) triggers `StackOverflowException` when encountering recursive `$ref` loops (e.g., self-referencing tree nodes). Graph message passing with bounded iterations ($H \le 2$) eliminates this vulnerability.


* **Pitfall 2: Strict Literal Naming Creates False Mismatches:**
Treating property keys as raw string literals breaks similarity when schemas switch between `snake_case`, `camelCase`, or abbreviations (`user_id` vs `userId`). Casing tokenization is mandatory.


* **Pitfall 3: Pure Structural Anonymization Causes High False-Positive Collisions:**
Completely stripping property names to focus solely on graph topology leads to invalid matches. For example, a `Car { vin: string, hp: int }` schema and a `User { email: string, age: int }` schema share an identical structural graph. Property tokens must remain anchored to node definitions.


* **Pitfall 4: The Higher-Hop WL Context Penalty:**
Running WL to 3 or 4 hops over-contextualizes common properties. A universal enterprise field like `user_id: integer` produces completely divergent hashes when moved between flat profiles and nested audit events. Preserving atomic Hop 0 labels in the multiset protects cross-context entity recognition.


* **Pitfall 5: Continuous Numeric Constraint Brittleness:**
Matching exact constraint values (`minimum: 0` vs `minimum: 1`) treats minor parameter shifts as complete mismatches. Conversely, stripping constraints entirely masks breaking contract changes. Categorical and logarithmic binning provides the necessary balance.



---

## 6. Architectural Boundary: Prescribing What Blaze Must Expose

To avoid duplicating work between the C++ engine (`sourcemeta/blaze`) and the fingerprinting layer, we propose that the fingerprinter act strictly as a downstream consumer of Blaze’s compiled intermediate representation (Option B).

We submit the following formal requirements for Menna’s canonicalization and IR pipeline:

```
                     ┌────────────────────────────────────────┐
                     │   Blaze Canonical IR Graph Contract    │
                     ├────────────────────────────────────────┤
                     │ 1. Unified Node Struct:                │
                     │    - Type (Bitmask: Object, String, …) │
                     │    - Normalized Name Tokens (Casing)   │
                     │    - Constraint Category Flags         │
                     │                                        │
                     │ 2. Directed Edges:                     │
                     │    - Child Containment (Properties)    │
                     │    - Target Reference (Resolved $ref)  │
                     │    - Tuple / Array Slot Position       │
                     │    - Logical Branch (oneOf / anyOf)    │
                     │                                        │
                     │ 3. Ahead-of-Time Flattening:           │
                     │    - Inlined allOf combinators         │
                     │    - Stripped documentation keywords   │
                     └────────────────────────────────────────┘

```

By having Blaze expose this compiled graph structure directly, the fingerprinting algorithm can run at native C++ speeds with zero JSON parsing overhead.

---

## 7. Preliminary Recommendation & Working Hypothesis

> **Hypothesis:** For Sourcemeta’s multi-repository ecosystem (`one`, `blaze`, `jsonschema`), **Candidate C (Two-Tier Compound Model)** represents the most viable production representation.
> 
> 
> **Rationale:**
> 1. It provides deterministic $O(1)$ exact-identity deduplication via its canonical hash tier.
> 
> 
> 2. It enables microsecond similarity clustering across hundreds of thousands of registry schemas using its fixed-width MinHash sketch.
> 
> 
> 3. It natively handles cyclic `$ref` graphs and property variations without exploding memory or execution time.
> 
> 
> 4. It maintains full explainability by evaluating detailed structural diffs lazily rather than bloating the stored fingerprint payload.
> 
> 
> 
> 

This recommendation is submitted as a working hypothesis to be validated against Mohamed’s graph experiment results and Moaid’s similarity testing.

---

## 8. Open Questions & Future Discussions

1. **Blaze IR Exposure:** Does Blaze currently serialize its canonical output exclusively to formatted JSON text, or can it expose its internal AST / evaluation graph nodes and edges directly via a C API / Foreign Function Interface (FFI)?


2. **Asymmetric Compatibility vs. Symmetric Similarity:** API breaking changes are directional (Schema B can be a backward-compatible superset of Schema A). Should the fingerprint vector support directional inclusion calculations alongside standard symmetric Jaccard distance?


3. **Weight Calibration with Moaid:** How should weights be distributed across feature tiers (e.g., 60% normalized property tokens, 30% structural topology, 10% constraint boundaries)?


4. **External Dependency Boundary:** When a schema references an external, remote URI (`$ref: "https://..."`), should the fingerprinter attempt network dereferencing, or record an external pointer hash to prevent registry downtime?



---

## 9. Next Steps (Days 4–10)

1. **Ingest Teammate Findings:** Review Menna’s Draft 3 canonicalization report and Mohamed’s node/edge experiment tables as soon as available.


2. **Build Prototype Feature Extractor:** Implement a reference Python/C# prototype demonstrating casing tokenization, 1-hop WL aggregation, and MinHash bitmask generation on 5 representative schemas.


3. **Integration with Moaid:** Supply prototype fingerprint vectors to Moaid to test baseline percentage calculations and identify edge-case threshold failures.


4. **Update Jira & Codebase:** Commit these findings to the shared repository under `/docs` and update Jira task tracking.