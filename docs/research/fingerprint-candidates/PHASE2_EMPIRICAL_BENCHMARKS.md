# Phase 2 Investigation: Empirical Benchmarks & Fingerprint Algorithms

* **Author:** Eyad Tamer Naguib
* **Role / Track:** Person 3 — Fingerprinting Algorithms (Phase 2 Empirical Prototyping)
* **Collaborators / Ecosystem:** Menna (Blaze Canonicalization), Mohamed (Graph Features), Moaid (Evaluation & Grouping), Nariman (SWE API & Web UI)
* **Target Platforms:** `JsonSchemaSimilarity.Core`, `JsonSchemaSimilarity.Api`, and `sourcemeta/one`
* **Status:** Empirical Prototypes & Benchmarked Evidence
* **Prior Phase Reference:** For the preliminary research on candidate representations and Weisfeiler-Lehman graph kernels, see [PHASE1_CONCEPTUAL_DESIGN.md](./PHASE1_CONCEPTUAL_DESIGN.md).

---

## 1. Phase 2 Scope & Objectives

In Phase 2, research transitioned from conceptual hypotheses to empirical prototyping to fulfill Juan's core requirements:
1. **Universal Hashing:** Hash any JSON Schema input regardless of size or depth.
2. **Compact Fingerprint Size:** Produce bounded, predictable byte sizes even for enterprise schemas.
3. **Cheap Comparison Latency:** Enable sub-microsecond pairwise similarity operations.
4. **Empirical Measurement:** Replace all unmeasured README placeholders with real benchmarks (byte sizes, generation latencies, and pairwise comparison latencies).

To evaluate similarity-preserving hashing against exact baselines, three algorithm families were prototyped in `prototype_fingerprinters.py`:
* **SHA-256 (Baseline):** Deterministic exact-equality check.
* **MinHash ($K=64, 128$):** Locality-sensitive hashing approximating Jaccard set similarity.
* **SimHash (64-bit, 128-bit):** Locality-sensitive projection approximating Cosine / Hamming distance.

---

## 2. Empirical Benchmark Results (Measured Figures)

All benchmarks were recorded on Python 3.14 (single-threaded execution) using `person-a.json` (8 extracted syntactic/structural features) as the baseline input schema. 
* **Generation times** were averaged over 1,000 iterations.
* **Pairwise comparison times** were averaged over 10,000 iterations.

### Performance & Physical Footprint Matrix

| Algorithm | Stored FP Size (Bytes) | Generation Latency ($\mu\text{s}$) | Pairwise Comp Latency ($\text{ns}$) | Time Complexity |
| :--- | :--- | :--- | :--- | :--- |
| **SHA-256 (Baseline)** | **64 bytes** (hex) / 32 raw | **3.28 $\mu\text{s}$** | **55.85 ns** | $O(1)$ byte equality |
| **MinHash ($K=64$)** | **256 bytes** | **123.88 $\mu\text{s}$** | **3,504.65 ns** | $O(K)$ array scan |
| **MinHash ($K=128$)** | **512 bytes** | **268.63 $\mu\text{s}$** | **6,550.89 ns** | $O(K)$ array scan |
| **SimHash (64-bit)** | **8 bytes** | **61.50 $\mu\text{s}$** | **186.98 ns** | $O(1)$ bitwise XOR + `POPCNT` |
| **SimHash (128-bit)** | **16 bytes** | **116.65 $\mu\text{s}$** | **188.12 ns** | $O(1)$ bitwise XOR + `POPCNT` |

### Key Benchmark Takeaways:
* **Footprint:** SimHash-64 produces a constant **8-byte** footprint (64 bits), satisfying the requirement for minimal storage footprint across large catalogs. MinHash requires **256 to 512 bytes** due to storing lists of 32-bit integers.
* **Speed:** Comparing two SimHash fingerprints takes **$\approx 187\text{ ns}$**, which is roughly $20\times$ faster than MinHash's array comparison ($3.5 - 6.5\ \mu\text{s}$).

---

## 3. Evaluation on Shared Labelled Pairs (`docs/research/dataset/`)

The prototypes were evaluated against the official benchmark pairs in `labelled-pairs.json` to observe behavior across reordering, property alterations, and constraint changes:

| Pair ID | Expected Relationship | SHA-256 | MinHash (64) | MinHash (128) | SimHash (64) | SimHash (128) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **CASE-01** | `identical` | **1.00** | **1.00** | **1.00** | **1.00** | **1.00** |
| **CASE-02** | `equivalent` (reordered properties) | **1.00** | **1.00** | **1.00** | **1.00** | **1.00** |
| **CASE-03** | `equivalent` (inline vs `$ref`) | **0.00** | **0.23** | **0.26** | **0.62** | **0.67** |
| **CASE-04** | `very_similar` (minimum: 0 $\to$ 18) | **0.00** | **0.92** | **0.92** | **0.91** | **0.91** |
| **CASE-05** | `similar` (age property removed) | **0.00** | **0.73** | **0.74** | **0.89** | **0.84** |
| **CASE-06** | `similar` (email property added) | **0.00** | **0.55** | **0.59** | **0.80** | **0.85** |
| **CASE-07** | `very_similar` (fullname renamed) | **0.00** | **0.58** | **0.61** | **0.70** | **0.73** |
| **CASE-08** | `very_similar` (age type int $\to$ num) | **0.00** | **0.72** | **0.77** | **0.89** | **0.91** |
| **CASE-09** | `unrelated` (person vs event) | **0.00** | **0.08** | **0.12** | **0.58** | **0.60** |
| **CASE-10** | `very_similar` (nested profile variations) | **0.00** | **0.91** | **0.91** | **0.78** | **0.84** |
| **CASE-11** | `unrelated` (person vs product) | **0.00** | **0.08** | **0.09** | **0.50** | **0.50** |

---

## 4. Empirical Insights & Analysis

### 1. Concrete Verification of Ordinary Hashing Failure
SHA-256 returned **0.00** across cases 03 through 10. Even when two schemas differed only by an age constraint threshold (`minimum: 0` vs `18`), the cryptographic avalanche effect flipped the entire digest. This confirms Juan's instruction that cryptographic hashing is only viable as an exact-match index.

### 2. Discrimination and the SimHash Noise Floor
* **MinHash** provides clean separation on unrelated schemas: CASE-09 and CASE-11 scored **0.08–0.12**, reflecting near-zero set overlap.
* **SimHash** exhibits an orthogonal noise floor around **0.50** for unrelated schemas. Because two random, uncorrelated bit sequences match on roughly 50% of bits by chance, SimHash similarity scores compress into the range $[0.50, 1.00]$. Similarity thresholds must be calibrated above $0.70$ when using SimHash.

### 3. Empirical Proof for Blaze Canonicalization (CASE-03)
In **CASE-03** (inline schema vs `$ref`), MinHash scored only **0.23–0.26**. Syntactic tokenization alone cannot recognize that an external `$ref` and an inlined object represent identical data contracts. This provides empirical justification for consuming Menna's Blaze canonicalization output, which dereferences and normalizes internal pointers prior to feature extraction.

---

## 5. Candidate Grouping via MinHash LSH Banding (Measured Benchmarks)

To prevent $O(N^2)$ comparison explosion across large schema catalogs, MinHash signatures ($K=128$) were partitioned into $b=16$ bands of $r=8$ rows ($16 \times 8 = 128$):
* A candidate pair is flagged only if two schemas collide in the same hash bucket in **at least one band**.
* The theoretical collision probability is $P(\text{Candidate}) = 1 - (1 - s^r)^b$.

### Empirical Results on Shared Dataset (14 Schemas)

| Metric | Measured Value | Analysis / Significance |
| :--- | :--- | :--- |
| **Total Valid Schemas Indexed** | **14** | All valid test schemas across the shared dataset. |
| **Total Possible Pairs ($N(N-1)/2$)** | **91 pairs** | Full brute-force comparison space. |
| **Candidate Pairs Retained by LSH** | **13 pairs** | Only schemas sharing identical sub-bands collided. |
| **Comparisons Avoided** | **78 (85.7% reduction)** | Over 85% of brute-force CPU comparisons eliminated. |
| **Minimum Similarity of Retained Pairs** | **0.74** | All retained pairs represent true positive structural matches. |
| **False Positive Noise** | **0%** | Unrelated schemas (`event`, `product`) were completely bypassed. |

---

## 6. Phase 2 Deliverable Status & Next Steps

1. **Evaluation Handoff (Moaid):** Export the comparative similarity matrix to Moaid for precision, recall, and ranking evaluation.
2. **Core/API Integration (Nariman):** Adapt the standalone MinHash/SimHash routines into `JsonSchemaSimilarity.Core` under the `IFingerprinter` interface.
3. **Ingest Teammate Exports (Day 3):** Hook Mohamed's exported graph token sets and Menna's serialized Blaze node outputs into the prototype feature extractor.