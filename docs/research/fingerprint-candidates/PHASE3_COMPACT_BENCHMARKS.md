# Phase 3: Compact Fingerprinting & Exactness Benchmarks

## 1. Experiment Metadata

- **Repository Commit:** `7b70ae3`
- **Blaze Commit:** `a5a019aa49139e7cd21accd52ad2c65f66afff16`
- **Fixed Seed:** `42`
- **Command:** `python docs/research/fingerprint-candidates/phase3_benchmark.py`
- **Inputs:**
  - Raw schemas: `docs/research/dataset/schemas/` + `labelled-pairs.json` + synthetic `minimum: 0` vs `minimum: 18` pair.
  - Canonical schemas: `docs/research/blaze-canonicalization/schemas/*.canonical.json` serialized via `serialize_nodes.py`.

## 2. Expectations (Juan's Requirements)

1. **Fingerprint length:** Strictly **≤ 100 characters** for any schema (counting the full string).
2. **Exactness:** Returns **100.00% only** when two schemas are semantically/canonically identical.
3. **Small constraint sensitivity:** A small change (e.g., `minimum: 0` vs `minimum: 18`) scores **high (>90%)** but **< 100%**.

## 3. Hybrid Fingerprint Format (≤ 100 Chars)

To guarantee Rule 2 despite probabilistic hashing, every candidate uses a two-part Base64URL format:
`<11-char SHA-256 prefix>:<up to 88-char similarity signature>` (max **100 chars** total).

- If the 64-bit exact hashes match → return **100.00%**.
- If they differ → compute similarity from the signature and cap the result at **99.90%** (`0.999`).

---

## 4. Experiment 1: Length vs. Accuracy (Raw Schemas)

Measured Mean Absolute Error (MAE) against Exact Jaccard across fingerprint length budgets (`L = 100, 80, 64, 48` chars):

| Algorithm                    | L=100 MAE  |  L=80 MAE  |  L=64 MAE  |  L=48 MAE  | `min:0` vs `min:18` (L=100) |
| :--------------------------- | :--------: | :--------: | :--------: | :--------: | :-------------------------: |
| **MinHash-32bit** (Baseline) |   0.0522   |   0.0746   |   0.0982   |   0.0934   |  81.25% _(Jaccard=83.33%)_  |
| **b-bit MinHash (b=1)**      |   0.0232   |   0.0304   |   0.0374   |   0.0442   |  84.85% _(Jaccard=83.33%)_  |
| **b-bit MinHash (b=2)**      |   0.0231   | **0.0170** | **0.0243** | **0.0357** |  81.82% _(Jaccard=83.33%)_  |
| **b-bit MinHash (b=4)**      | **0.0168** |   0.0239   |   0.0272   |   0.0380   |  83.03% _(Jaccard=83.33%)_  |
| **b-bit MinHash (b=8)**      |   0.0271   |   0.0279   |   0.0481   |   0.0411   |  81.75% _(Jaccard=83.33%)_  |
| **OPH-bBit (b=4)**           |   0.0573   |   0.0863   |   0.0593   |   0.1019   |  79.80% _(Jaccard=83.33%)_  |
| **SimHash**                  |   0.1935   |   0.1977   |   0.1943   |   0.1958   |  85.98% _(Jaccard=83.33%)_  |

**Observations:**

- **`b-bit MinHash (b=4)`** is the most accurate at `L=100` (**0.0168 MAE**, ~3× more accurate than standard 32-bit MinHash).
- **`b-bit MinHash (b=2)`** degrades most gracefully at tighter budgets (`L=80, 64, 48`).
- **OPH-bBit** underperforms on small schemas due to empty buckets; **SimHash** diverges from Jaccard because it estimates angular/cosine similarity.
- On the tiny 2-property raw `min:0` vs `min:18` schema, Exact Jaccard itself is 83.33% because the schema has very few total tokens.

---

## 5. Experiment 2: Whole-Schema vs. Per-Node (Blaze Canonical Output)

Tested using `b-bit MinHash (b=4)` at `L=100` on Blaze canonicalized schemas serialized via `serialize_nodes.py`:

| Pair                            | Whole-Schema | Per-Node Avg | Nodes (A/B) | Note                                      |
| :------------------------------ | :----------: | :----------: | :---------: | :---------------------------------------- |
| `01-basic` vs `02-reordered`    | **100.00%**  | **100.00%**  |     4/4     | Identical after canonicalization          |
| `05-with-ref` vs `06-inline`    | **100.00%**  | **100.00%**  |     4/4     | `$ref` vs inline (semantically identical) |
| `01-basic` vs `17-min-changed`  |  **92.73%**  |  **91.72%**  |     4/4     | Small constraint change                   |
| `01-basic` vs `18-prop-added`   |    98.38%    |    99.60%    |     4/4     | Property added                            |
| `01-basic` vs `03-renamed`      |    79.80%    |    94.95%    |     4/4     | Property renamed                          |
| `01-basic` vs `19-prop-removed` |    61.21%    |    77.07%    |     4/3     | Property removed                          |
| `16a-integer` vs `16b-number`   |    58.79%    |    55.29%    |     3/3     | `integer` vs `number`                     |
| `01-basic` vs `09-unrelated`    |  **7.07%**   |    16.57%    |     4/2     | Unrelated                                 |

---

## 6. Comparison Against Juan's Requirements & Unexpected Findings

- **Best Candidate So Far:** **Whole-Schema `b-bit MinHash (b=4)`** with the 11-char SHA-256 exact prefix.
  - Meets **≤ 100 chars** natively (1 fingerprint per schema; Per-Node requires $N$ fingerprints per schema).
  - Meets **strict 100% exactness** (`01-basic` vs `02-reordered` and `05-with-ref` vs `06-inline` = 100.00%; no non-identical pair hits 100%).
  - Meets **>90% and <100% on small constraint changes** (`01-basic` vs `17-min-changed` = **92.73%**).
  - Gives cleaner separation on unrelated schemas (**7.07%** vs 16.57% for Per-Node).
- **Unexpected Finding to Investigate in Track 2:** `01-basic` vs `18-prop-added` scored **98.38%** (higher than `17-min-changed` at 92.73%), likely because 5-char shingles overlap heavily when an added property reuses existing type/constraint strings. This will be re-evaluated once Mohammed's structured token sets and the SchemaStore canonical outputs are ready.
