# SchemaStore (1,033 Files) & Token-Set Benchmarks (Item 6)

- **Algorithm:** `compact-bbit-minhash-v1` (100 chars fixed: 11-char SHA-256 prefix + 88-char 4-bit MinHash, `K=132`, `SEED=42`)
- **Script:** [`schemastore_benchmark.py`](./schemastore_benchmark.py)
- **Repository Commit:** `2360843`
- **Blaze Submodule Commit:** `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`

---

## 1. Benchmark Scope & Pending Teammate Inputs

| Input Mode | Source Tested | File Count | Status |
| :--- | :--- | :---: | :--- |
| **Raw SchemaStore** | `MoaidHashem3/schemastore` (`cd7455a` / `src/schemas/json`) | **1,033** | **Measured below** |
| **Blaze Canonical Outputs** | `docs/research/blaze-canonicalization/schemas/*.canonical.json` | **28** | **Measured below** *(924 SchemaStore canonical outputs not yet committed by Menna)* |
| **Mohammed Token Sets** | `origin/mohamedAbdelhamied123-patch-1` (`*_features.json`) | **14** | **Measured below** *(1,033 SchemaStore token sets not yet exported by Mohammed)* |

When Menna commits the SchemaStore canonical outputs and Mohammed merges his SchemaStore token-set exports, re-run the exact same script:

```powershell
python docs/research/fingerprint-candidates/schemastore_benchmark.py `
  --schemastore-dir <path/to/schemastore/src/schemas/json> `
  --canonical-dir <path/to/schemastore-canonical> `
  --tokens-dir <path/to/schemastore-tokens>
```

---

## 2. Raw SchemaStore Benchmark (1,033 Schemas)

| Metric | Measured Result |
| :--- | :--- |
| **Total JSON files processed** | **1,033** |
| **Successfully fingerprinted** | **1,033** (`0` parse errors) |
| **Fingerprint length range** | **100 – 100 chars** (100% pass Juan's `<= 100` rule) |
| **Total generation time (8 workers)** | **73.0127 s** (`201.289 ms` average per-schema CPU time across 1.67M total tokens) |
| **Pairwise comparison latency** | **7.25 µs / pair** |
| **LSH candidate pairs (`22 bands × 6 nibbles`)** | **1,665 pairs** in **0.0224 s** (out of 533,028 total pairs → **99.69% pruning**) |
| **Exact `100.00%` duplicate groups** | **3 pairs** (all verified identical parsed JSON: `databricks-asset-bundles` = `declarative-automation-bundles`, `sarif-2.1.0-rtm.5` = `sarif`, `sarif-external-property-file-2.1.0-rtm.5` = `sarif-external-property-file`) |
| **Background 10,000-pair sample** | **Mean: 1.44%**, **Median: 0.61%**, **95th percentile: 4.65%** |

### Top Non-Exact SchemaStore Pairs Surfaced by LSH

| Score | Schema A | Schema B |
| :---: | :--- | :--- |
| **99.90%** | `abc-clinical-demand-forecast-3.0.0.json` | `abc-clinical-demand-forecast-4.0.0.json` |
| **99.90%** | `abc-clinical-demand-forecast-5.3.0.json` | `abc-clinical-demand-forecast-6.0.0.json` |
| **99.90%** | `abc-inventory-module-data-5.1.0.json` | `abc-inventory-module-data-5.2.0.json` |
| **99.90%** | `abc-supply-plan-11.2.0.json` | `abc-supply-plan-11.3.0.json` |
| **99.90%** | `aiproj-1.10.json` | `aiproj-1.11.json` |
| **99.90%** | `airlock-microgateway-3.1.json` | `airlock-microgateway-3.2.json` |
| **99.90%** | `apollo-router-2.8.1.json` | `apollo-router-2.8.2.json` |
| **99.90%** | `base-04.json` | `base.json` |
| **99.90%** | `bxci.schema-1.0.1.json` | `bxci.schema-1.0.json` |
| **99.90%** | `cryproj.55.schema.json` | `cryproj.dev.schema.json` |

Every top pair is a genuine schema version/variant pair (capped at `99.90%`, never falsely returning `100%`), while the random SchemaStore background averages **1.44%** (`p95 = 4.65%`).

---

## 3. Blaze Canonical Outputs (28 Committed Samples)

- **Files fingerprinted:** `28 / 28` (`0` errors), **Max Length:** `100` chars, **Generation time:** `0.1 s` (`3.571 ms/schema`).
- **All-pairs (`378` pairs) mean similarity:** `22.53%`.
- **Exact `100.00%` pairs (`2`):**
  1. `01-basic.canonical.json` ↔ `02-reordered.canonical.json`
  2. `22-draft06.canonical.json` ↔ `23-draft07.canonical.json` *(Note: their `definitions` graphs and `allOf` roots are identical; only the top-level `"$schema"` draft URI differs, which `serialize_nodes.py` excludes from the serialized graph.)*
- **Top non-exact pairs:**
  - `24-draft2019-09` ↔ `25-draft2020-12`: **99.90%**
  - `01-basic` ↔ `17-min-changed`: **94.34%**
  - `21-draft04` ↔ `22-draft06` / `23-draft07`: **86.26%**
  - `01-basic` ↔ `18-prop-added`: **82.22%**

---

## 4. Mohammed's Exported Token Sets (14 Dataset Schemas) vs. Raw Schemas

Evaluated on Mohammed's exported `*_features.json` token sets from `origin/mohamedAbdelhamied123-patch-1`:

- **Files fingerprinted:** `14 / 14`, **Max Length:** `100` chars, **Generation time:** `0.0417 s` (`2.977 ms/schema`).

| Case | Relationship | Raw `compact-bbit-minhash-v1` | Mohammed Token Set (Exact Jaccard) | Mohammed Token Set (`compact-bbit-minhash-v1`) |
| :--- | :--- | :---: | :---: | :---: |
| **CASE-01** | `identical` | **100.00%** | 100.00% | **100.00%** |
| **CASE-02** | `equivalent` (order) | **100.00%** | 100.00% | **100.00%** |
| **CASE-03** | `equivalent` (`$ref` vs inline) | 11.92% | 84.62% | **91.92%** |
| **CASE-04** | `very_similar` (`min` added) | 74.95% | 96.00% | **98.38%** |
| **CASE-05** | `similar` (email added) | 72.53% | 82.76% | **78.18%** |
| **CASE-06** | `similar` (age removed) | 64.44% | 66.67% | **73.33%** |
| **CASE-07** | `very_similar` (renamed) | 36.16% | 71.43% | **68.48%** |
| **CASE-08** | `very_similar` (`int`→`num`) | 78.18% | 67.86% | **83.84%** |
| **CASE-09** | `unrelated` (`person` vs `product`) | **9.49%** | 29.27% | 35.35% |
| **CASE-10** | `very_similar` (nested) | **92.73%** | 96.77% | **95.96%** |
| **CASE-11** | `unrelated` (`product` vs `event`) | **6.26%** | 24.00% | 25.66% |

**Key Takeaway (Raw vs. Canonical/Token-Set Trade-off):**
- **Mohammed's canonicalized token sets** dramatically improve structural recall on `$ref` vs inline (**CASE-03:** `91.92%` vs `11.92%` raw) and `minimum` addition (**CASE-04:** `98.38%` vs `74.95%` raw), because Blaze expands implicit defaults and dereferences `$ref` before Mohammed extracts features.
- **Raw `compact-bbit-minhash-v1`** gives much sharper separation on unrelated schemas (**CASE-09:** `9.49%` vs `35.35%`; **CASE-11:** `6.26%` vs `25.66%`), because Mohammed's shared Blaze-boilerplate tokens (`additionalProperties:schema`, `node:object`, `relationship:extends`) inflate baseline overlap on small schemas.

---

## Appendix: Raw Run Output

```text
[RAW SCHEMASTORE] dir=<schemastore-clone>/src/schemas/json
  Files=1033, Fingerprinted=1033, Errors=0, Length=100..100 chars
  Gen time=73.0127s (201.289 ms/schema), Comp time=7.25 us/pair
  Exact duplicate groups=3 ([['databricks-asset-bundles.json', 'declarative-automation-bundles.json'], ['sarif-2.1.0-rtm.5.json', 'sarif.json'], ['sarif-external-property-file-2.1.0-rtm.5.json', 'sarif-external-property-file.json']]), LSH candidate pairs=1665 (in 0.0224s), LSH 100% pairs=3
  Background 10k-pair sample: mean=1.44%, median=0.61%, p95=4.65%
  Top non-exact LSH pairs:
     99.90% | abc-clinical-demand-forecast-3.0.0.json <-> abc-clinical-demand-forecast-4.0.0.json
     99.90% | abc-clinical-demand-forecast-5.3.0.json <-> abc-clinical-demand-forecast-6.0.0.json
     99.90% | abc-inventory-module-data-5.1.0.json <-> abc-inventory-module-data-5.2.0.json
     99.90% | abc-supply-plan-11.2.0.json <-> abc-supply-plan-11.3.0.json
     99.90% | abc-supply-plan-11.4.0.json <-> abc-supply-plan-12.0.0.json
     99.90% | aiproj-1.10.json <-> aiproj-1.11.json
     99.90% | aiproj-1.5.json <-> aiproj-1.6.json
     99.90% | airlock-microgateway-3.1.json <-> airlock-microgateway-3.2.json
     99.90% | apollo-router-2.8.1.json <-> apollo-router-2.8.2.json
     99.90% | apollo-router-2.8.1.json <-> apollo-router-2.9.0.json
     99.90% | apollo-router-2.8.2.json <-> apollo-router-2.9.0.json
     99.90% | base-04.json <-> base.json
     99.90% | bxci.schema-1.0.1.json <-> bxci.schema-1.0.json
     99.90% | cryproj.55.schema.json <-> cryproj.dev.schema.json
     99.90% | cryproj.55.schema.json <-> cryproj.json

[BLAZE CANONICAL] dir=docs\research\blaze-canonicalization\schemas
  Files=28, Fingerprinted=28, Errors=0, MaxLen=100, Gen=0.1s (3.571 ms/schema)
  All-pairs=378, Mean=22.53%, Exact 100% pairs=[('01-basic.canonical.json', '02-reordered.canonical.json'), ('22-draft06.canonical.json', '23-draft07.canonical.json')]
  Top non-exact pairs:
     99.90% | 24-draft2019-09.canonical.json <-> 25-draft2020-12.canonical.json
     94.34% | 01-basic.canonical.json <-> 17-min-changed.canonical.json
     94.34% | 02-reordered.canonical.json <-> 17-min-changed.canonical.json
     86.26% | 21-draft04.canonical.json <-> 22-draft06.canonical.json
     86.26% | 21-draft04.canonical.json <-> 23-draft07.canonical.json
     82.22% | 01-basic.canonical.json <-> 18-prop-added.canonical.json
     82.22% | 02-reordered.canonical.json <-> 18-prop-added.canonical.json
     78.18% | 17-min-changed.canonical.json <-> 18-prop-added.canonical.json
     72.53% | 01-basic.canonical.json <-> 04-renamed-flipped.canonical.json
     72.53% | 02-reordered.canonical.json <-> 04-renamed-flipped.canonical.json

[MOHAMMED TOKEN SETS] dir=<mohammed-tokens-from-patch-1>
  Files=14, Fingerprinted=14, MaxLen=100, Gen=0.0417s (2.977 ms/schema)
  Labelled pairs comparison:
    CASE-01 (identical   ) | ExactJ=100.00% | Compact=100.00% | person-a.json vs person-identical-copy.json
    CASE-02 (equivalent  ) | ExactJ=100.00% | Compact=100.00% | person-a.json vs person-property-order.json
    CASE-03 (equivalent  ) | ExactJ= 84.62% | Compact= 91.92% | address-inline.json vs address-ref.json
    CASE-04 (very_similar) | ExactJ= 96.00% | Compact= 98.38% | person-a.json vs person-age-minimum-18.json
    CASE-05 (similar     ) | ExactJ= 82.76% | Compact= 78.18% | person-a.json vs person-email-added.json
    CASE-06 (similar     ) | ExactJ= 66.67% | Compact= 73.33% | person-a.json vs person-age-removed.json
    CASE-07 (very_similar) | ExactJ= 71.43% | Compact= 68.48% | person-a.json vs person-fullname-renamed.json
    CASE-08 (very_similar) | ExactJ= 67.86% | Compact= 83.84% | person-a.json vs person-age-number.json
    CASE-09 (unrelated   ) | ExactJ= 29.27% | Compact= 35.35% | person-a.json vs product.json
    CASE-10 (very_similar) | ExactJ= 96.77% | Compact= 95.96% | nested-profile-a.json vs nested-profile-b.json
    CASE-11 (unrelated   ) | ExactJ= 24.00% | Compact= 25.66% | product.json vs event.json
```

