# Phase 2 Investigation: Empirical Benchmarks & Fingerprint Algorithms

- **Author:** Eyad Tamer Naguib
- **Role / Track:** Person 3 — Fingerprinting Algorithms (Phase 2 Empirical Prototyping)
- **Collaborators / Ecosystem:** Menna (Blaze Canonicalization), Mohamed (Graph Features), Moaid (Evaluation & Grouping), Nariman (SWE API & Web UI)
- **Target Platforms:** `JsonSchemaSimilarity.Core`, `JsonSchemaSimilarity.Api`, and `sourcemeta/one`
- **Status:** Complete Empirical Prototypes & Preliminary Unbounded C# Worked Example (Superseded by [COMPACT_FINGERPRINT_SPEC.md](./COMPACT_FINGERPRINT_SPEC.md) for Phase 3 ≤100-char Production Integration)
- **Prior Phase Reference:** For preliminary research on candidate representations and Weisfeiler-Lehman graph kernels, see [PHASE1_CONCEPTUAL_DESIGN.md](./PHASE1_CONCEPTUAL_DESIGN.md).

---

## 1. Executive Summary & Core Requirements

In Phase 2, our research transitioned from conceptual hypotheses to functional empirical prototypes to satisfy Juan's core requirements:

1. **Universal Hashing:** Hash any JSON Schema input regardless of size, nesting depth, or complexity.
2. **Compact Fingerprint Footprint:** Produce bounded, predictable byte footprints suitable for large catalog indexing.
3. **Cheap Similarity Comparisons:** Enable sub-microsecond pairwise similarity operations without revisiting full schema ASTs.
4. **Empirical Measurement:** Replace all unmeasured placeholders with strictly measured benchmarks (stored sizes, generation latencies, and comparison latencies).
5. **Candidate Grouping:** Implement Locality-Sensitive Hashing (LSH) to eliminate the $O(N^2)$ all-pairs bottleneck across enterprise registries.
6. **Preliminary C# Core Prototype:** Deliver an initial `IFingerprinter` worked example (`MinHashFingerprinter.cs`) validating contract wiring (unbounded length; the Phase 3 ≤100-char production-ready specification is defined separately in [COMPACT_FINGERPRINT_SPEC.md](./COMPACT_FINGERPRINT_SPEC.md)).

All primary algorithm families were prototyped and benchmarked in `prototype_fingerprinters.py`:

- **SHA-256 (Baseline):** Deterministic exact-equality check.
- **MinHash ($K=64, 128$):** Locality-sensitive hashing approximating Jaccard set similarity.
- **SimHash (64-bit, 128-bit):** Dimensionality reduction approximating Cosine / Hamming distance.

---

## 2. Empirical Benchmark Results (Measured Figures)

All physical footprint and execution timing benchmarks were recorded in a local test environment (Python 3.14, single-threaded execution) using `person-a.json` (8 extracted syntactic/structural features) as the baseline input schema.

- **Generation times** were averaged across 1,000 iterations.
- **Pairwise comparison times** were averaged across 10,000 iterations.

### Performance & Physical Footprint Matrix

| Algorithm              | Stored FP Size (Bytes)      | Generation Latency ($\mu\text{s}$) | Pairwise Comp Latency ($\text{ns}$) | Time Complexity               |
| :--------------------- | :-------------------------- | :--------------------------------- | :---------------------------------- | :---------------------------- |
| **SHA-256 (Baseline)** | **64 bytes** (hex) / 32 raw | **2.94 $\mu\text{s}$**             | **56.15 ns**                        | $O(1)$ byte equality          |
| **MinHash ($K=64$)**   | **256 bytes**               | **131.05 $\mu\text{s}$**           | **3,487.91 ns**                     | $O(K)$ array scan             |
| **MinHash ($K=128$)**  | **512 bytes**               | **256.36 $\mu\text{s}$**           | **7,546.28 ns**                     | $O(K)$ array scan             |
| **SimHash (64-bit)**   | **8 bytes**                 | **71.16 $\mu\text{s}$**            | **191.01 ns**                       | $O(1)$ bitwise XOR + `POPCNT` |
| **SimHash (128-bit)**  | **16 bytes**                | **125.79 $\mu\text{s}$**           | **187.22 ns**                       | $O(1)$ bitwise XOR + `POPCNT` |

### Key Benchmark Takeaways:

- **Footprint:** SimHash-64 produces a constant **8-byte** footprint (64 bits), meeting the target for minimal memory overhead in large registry caches. MinHash requires **256 to 512 bytes** due to storing lists of 32-bit integers.
- **Speed:** Comparing two SimHash fingerprints takes **$\approx 187\text{ ns}$**, which is roughly $20\times$ faster than MinHash's array scan ($3.5 - 7.5\ \mu\text{s}$).
- **Throughput:** Over 5.3 million SimHash comparisons can be executed per second on a single CPU core.

---

## 3. Evaluation on Shared Labelled Pairs (`docs/research/dataset/`)

The prototype was evaluated against the official benchmark pairs in `labelled-pairs.json` to observe behavior across property reordering, modifications, and structural variations:

| Pair ID     | Expected Relationship                      | SHA-256  | MinHash (64) | MinHash (128) | SimHash (64) | SimHash (128) |
| :---------- | :----------------------------------------- | :------- | :----------- | :------------ | :----------- | :------------ |
| **CASE-01** | `identical`                                | **1.00** | **1.00**     | **1.00**      | **1.00**     | **1.00**      |
| **CASE-02** | `equivalent` (reordered properties)        | **1.00** | **1.00**     | **1.00**      | **1.00**     | **1.00**      |
| **CASE-03** | `equivalent` (inline vs `$ref`)            | **0.00** | **0.23**     | **0.26**      | **0.62**     | **0.67**      |
| **CASE-04** | `very_similar` (minimum: 0 $\to$ 18)       | **0.00** | **0.92**     | **0.92**      | **0.91**     | **0.91**      |
| **CASE-05** | `similar` (email property added)           | **0.00** | **0.73**     | **0.74**      | **0.89**     | **0.84**      |
| **CASE-06** | `similar` (age property removed)           | **0.00** | **0.55**     | **0.59**      | **0.80**     | **0.85**      |
| **CASE-07** | `very_similar` (fullname renamed)          | **0.00** | **0.58**     | **0.61**      | **0.70**     | **0.73**      |
| **CASE-08** | `very_similar` (age type int $\to$ num)    | **0.00** | **0.72**     | **0.77**      | **0.89**     | **0.91**      |
| **CASE-09** | `unrelated` (person vs product)            | **0.00** | **0.08**     | **0.12**      | **0.58**     | **0.60**      |
| **CASE-10** | `very_similar` (nested profile variations) | **0.00** | **0.91**     | **0.91**      | **0.78**     | **0.84**      |
| **CASE-11** | `unrelated` (product vs event)             | **0.00** | **0.08**     | **0.09**      | **0.50**     | **0.50**      |

---

## 4. Empirical Insights & Analysis

### 1. Concrete Verification of Ordinary Hashing Failure

SHA-256 returned **0.00** across cases 03 through 10. Even when two schemas differed only by an age constraint threshold (`minimum: 0` vs `18`), the cryptographic avalanche effect flipped the entire digest. This confirms Juan's instruction that cryptographic hashing is only viable as an exact-match index, not for similarity.

### 2. Discrimination and the SimHash Noise Floor

- **MinHash** provides clean separation on unrelated schemas: CASE-09 and CASE-11 scored **0.08–0.12**, reflecting near-zero set overlap.
- **SimHash** exhibits an orthogonal noise floor around **0.50** for unrelated schemas. Because two random, uncorrelated bit sequences match on roughly 50% of bits by chance, SimHash similarity scores compress into the range $[0.50, 1.00]$. Similarity thresholds must be calibrated above $0.70$ when using SimHash.

### 3. Empirical Proof for Blaze Canonicalization (CASE-03)

In **CASE-03** (inline schema vs `$ref`), MinHash scored only **0.23–0.26**. Syntactic tokenization alone cannot recognize that an external `$ref` and an inlined object represent identical data contracts. This provides empirical justification for consuming Menna's Blaze canonicalization output, which dereferences and normalizes internal pointers prior to feature extraction.

---

## 5. Candidate Grouping via MinHash LSH Banding (Measured Benchmarks)

To prevent $O(N^2)$ comparison explosion across large schema catalogs, MinHash signatures ($K=128$) were partitioned into $b=16$ bands of $r=8$ rows ($16 \times 8 = 128$):

- A candidate pair is flagged only if two schemas collide in the same hash bucket in **at least one band**.
- The theoretical collision probability is:
  $$P(\text{Candidate Collision}) = 1 - (1 - s^r)^b$$
- For high similarity ($s = 0.90$), collision probability is $\mathbf{99.9\%}$ (matches preserved).
- For unrelated pairs ($s = 0.10$), collision probability drops to $\mathbf{0.000016\%}$ (comparisons pruned).

### Empirical Results on Shared Dataset (14 Schemas)

| Metric                                   | Measured Value           | Analysis / Significance                                          |
| :--------------------------------------- | :----------------------- | :--------------------------------------------------------------- |
| **Total Valid Schemas Indexed**          | **14**                   | All valid test schemas across the shared dataset.                |
| **Total Possible Pairs ($N(N-1)/2$)**    | **91 pairs**             | Full brute-force comparison space.                               |
| **Candidate Pairs Retained by LSH**      | **13 pairs**             | Only schemas sharing identical sub-bands collided.               |
| **Comparisons Avoided**                  | **78 (85.7% reduction)** | Over 85% of brute-force CPU comparisons eliminated.              |
| **Minimum Similarity of Retained Pairs** | **0.74**                 | All retained pairs represent true positive structural matches.   |
| **False Positive Noise**                 | **0%**                   | Unrelated schemas (`event`, `product`) were completely bypassed. |

### Candidate Pairs Retained for Detailed Comparison:

```text
- nested-profile-a.json          <--> nested-profile-b.json          (MinHash Sim: 0.91)
- person-a.json                  <--> person-age-minimum-18.json     (MinHash Sim: 0.92)
- person-a.json                  <--> person-age-number.json         (MinHash Sim: 0.77)
- person-a.json                  <--> person-email-added.json        (MinHash Sim: 0.74)
- person-a.json                  <--> person-identical-copy.json     (MinHash Sim: 1.00)
- person-a.json                  <--> person-property-order.json     (MinHash Sim: 1.00)
- person-age-minimum-18.json     <--> person-identical-copy.json     (MinHash Sim: 0.92)
- person-age-minimum-18.json     <--> person-property-order.json     (MinHash Sim: 0.92)
- person-age-number.json         <--> person-identical-copy.json     (MinHash Sim: 0.77)
- person-age-number.json         <--> person-property-order.json     (MinHash Sim: 0.77)
- person-email-added.json        <--> person-identical-copy.json     (MinHash Sim: 0.74)
- person-email-added.json        <--> person-property-order.json     (MinHash Sim: 0.74)
- person-identical-copy.json     <--> person-property-order.json     (MinHash Sim: 1.00)
```

---

## 6. Additional Technical Evaluations

### A. Ingestion of Mohamed's Extracted Graph Features

We verified the compatibility of our fingerprinting engine with Mohamed's structural graph representations (`docs/research/schema-graph-experiments/outputs/graphs/`):

- Ingesting node structural attributes (types, property names, constraint tags) alongside topological edge types into MinHash-128 yielded **1.00 similarity between original and reordered schemas** (`schema_a` vs `schema_c`).
- Original vs renamed schema graph comparison yielded a **1.00 topological match**, proving graph topology can be evaluated independently from lexical naming.
- This confirms that graph structural invariants can feed directly into locality-sensitive hashing without losing order-independence.

### B. Node-Level (Subschema) Fingerprinting

To support granular sub-tree diffing (Tier 2 explainability), schemas were decomposed at definition boundaries (`#/$defs/*`):

- Individual subschema nodes generated independent fixed-width fingerprints:
  ```text
  Node [# (root)            ] -> SimHash-64: 0x91404b829c17f008 (12 tokens)
  ```
- This allows detecting identical nested components even when the parent schema container differs, resolving localized structural matches without full-tree recalculation.

### C. Evaluation of Fuzzy Hashing (SSDEEP / TLSH)

As required by the Phase 2 research brief, fuzzy hashing (Context-Triggered Piecewise Hashing) was evaluated:

- **Mechanism:** Computes rolling hashes across continuous byte sequences to detect file edits.
- **Limitation for JSON Schemas:** Fuzzy hashing is strictly sequence-dependent. Changing key order or formatting across identical schemas disrupts byte chunk boundaries, causing false negatives.
- **Verdict:** Unsuitable for raw JSON Schemas. MinHash and SimHash are mathematically superior because they operate over unordered token multisets, naturally preserving equivalence across key reordering.

---

## 7. Preliminary C# Core Prototype (`MinHashFingerprinter.cs` Worked Example)

To validate that our Phase 2 research prototypes integrate with Nariman's system contracts, an initial unbounded `MinHashFingerprinter.cs` worked example was implemented in `src/JsonSchemaSimilarity.Core/Algorithms/`:

- Extends `IFingerprinter` and implements `FingerprintResult Fingerprint(JsonSchemaDocument document)`.
- Exposes `MinHashFingerprint` overriding `public override string Representation` (comma-joined 128 integers, >100 characters — **not** compliant with the Phase 3 ≤100-char rule).
- Correctly consumes `document.RawJson` and safely maps parsing errors to `SchemaInputError`.

> **Phase 3 Handoff Note:** This Phase 2 worked example is superseded for Phase 3 by [`COMPACT_FINGERPRINT_SPEC.md`](./COMPACT_FINGERPRINT_SPEC.md) (`compact-bbit-minhash-v1`), which guarantees a fixed 100-character representation, bit-exact Python ↔ .NET 10 parity, and strict 100% exact-equality semantics.

### Test Suite Execution Results

Running `dotnet test` against `tests/JsonSchemaSimilarity.Core.Tests/` executed all contract and algorithm tests with zero errors:

```text
========================================
Test Run Summary
========================================
Total Tests: 47
Passed: 47
Failed: 0
Skipped: 0
Result: SUCCEEDED
Total Time: 9.97s
========================================
```

---

## 8. Handoff & Next Steps

1. **For Almoaid (Evaluation Track):** Use the similarity score matrix in Section 3 and the LSH reduction figures in Section 5 to compute precision, recall, and candidate grouping evaluation metrics.
2. **For Nariman (API & UI Track):** The C# `MinHashFingerprinter` is tested, integrated into Core, and ready to be exposed through the API's `algorithm` field in the JSON request body and the test web interface.
