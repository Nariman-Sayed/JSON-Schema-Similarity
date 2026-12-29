# Phase 4: One-at-a-Time Token & Canonicalization Ablations (Pre-`v2` Study)

## 1. Experiment Metadata

- **Status:** Preliminary ablation study on existing cases (PR 1 — unblocked Phase 4 work). **Does NOT replace or modify `compact-bbit-minhash-v1`.**
- **Repository Commit:** `608f954`
- **Blaze Submodule Commit:** `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`
- **Fixed Seed:** `42`
- **Fingerprint Budget:** Fixed **100 ASCII characters** (`11-char SHA-256 prefix` + `:` + `88-char 4-bit MinHash`, `K=132`)
- **Script:** [`phase4_v2_ablation.py`](./phase4_v2_ablation.py)
- **Command:** `python docs/research/fingerprint-candidates/phase4_v2_ablation.py`
- **Frozen `v1` Check:** All **23 schemas** and **15 pairs** in [`golden_fingerprints.json`](./golden_fingerprints.json) verified with **0 mismatches**.

---

## 2. Isolated Changes Tested (`T1`–`T4`)

Each change is toggled independently so its exact effect is visible before locking in `compact-bbit-minhash-v2`:

| Flag | Single Change Tested | Motivation |
| :--- | :--- | :--- |
| **`v1`** | Frozen baseline (`phase3_benchmark.py`) | Reference baseline; unchanged. |
| **`+T1`** | Sort unordered arrays (`required`, `enum`, array-valued `type`) in canonical form | `required: ["a","b"]` vs `["b","a"]` means the exact same thing (`v1` gave `99.90%`). |
| **`+T2`** | Sort `allOf`/`anyOf`/`oneOf` branches canonically, drop positional `[idx]` → `[*]`, and unwrap trivial single-element `{"allOf": [X]}` | Branch order in combinators and single-item `allOf` wrappers do not change meaning (`v1` dropped to `0%–31%`). |
| **`+T3`** | Cycle-safe local `$ref` resolution (`#/$defs/...`, `#/definitions/...`) and drop resolved top-level `$defs`/`definitions` | Inlined vs `$ref` (`CASE-03`) and renamed definitions (`Address` vs `Location`) mean the same thing (`v1` scored `11.92%–23.23%`). Sibling keywords are preserved. |
| **`+T4`** | Trim redundant `:present` tokens on non-constraint scalar leaves (keeps `:present` + `sign`/`scale` on numeric constraints and containers) | Reduces false overlap when two schemas share property names with different types. |
| **`T1+2+3`** | Combined semantic normalizations without `T4` | Tests whether `T1`–`T3` compose cleanly without lowering `very_similar` scores. |
| **`T1-4`** | All four changes combined | Full trade-off comparison. |

---

## 3. Measured Ablation Results

### Group A — Phase 2/3 Dataset (`docs/research/dataset/labelled-pairs.json`)

| Case ID | Expected | `v1` | `+T1` | `+T2` | `+T3` | `+T4` | `T1+2+3` | `T1-4` |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **CASE-01** | `identical` | 100.00% | 100.00% | 100.00% | 100.00% | 100.00% | **100.00%** | 100.00% |
| **CASE-02** | `equivalent` | 100.00% | 100.00% | 100.00% | 100.00% | 100.00% | **100.00%** | 100.00% |
| **CASE-03** | `equivalent` | 11.92% | 11.92% | 11.92% | **100.00%** | 9.49% | **100.00%** | 100.00% |
| **CASE-04** | `very_similar` | 74.95% | 74.95% | 74.95% | 74.95% | 69.29% | 74.95% | 69.29% |
| **CASE-05** | `similar` | 72.53% | 72.53% | 72.53% | 72.53% | 78.99% | 72.53% | 78.99% |
| **CASE-06** | `similar` | 64.44% | 64.44% | 64.44% | 64.44% | 66.87% | 64.44% | 66.87% |
| **CASE-07** | `very_similar` | 36.16% | 36.16% | 36.16% | 36.16% | 34.55% | 36.16% | 34.55% |
| **CASE-08** | `very_similar` | 78.18% | 78.18% | 78.18% | 78.18% | 74.14% | 78.18% | 74.14% |
| **CASE-09** | `unrelated` | 9.49% | 9.49% | 9.49% | 9.49% | 7.88% | 9.49% | 7.88% |
| **CASE-10** | `very_similar` | 92.73% | 92.73% | 92.73% | 92.73% | 87.88% | **92.73%** | 87.88% |
| **CASE-11** | `unrelated` | 6.26% | 6.26% | 6.26% | 6.26% | **0.00%** | 6.26% | **0.00%** |

### Group B — Mohammed's Phase 3 Structural Pairs (`graph-representation-structural-features/Schemas/schemas/`)

| Case ID | Expected | `v1` | `+T1` | `+T2` | `+T3` | `+T4` | `T1+2+3` | `T1-4` |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **MOH-ALLOF** | `very_similar` | 78.18% | 78.18% | 78.99% | 78.18% | 72.53% | 78.99% | 71.72% |
| **MOH-ANYOF** | `very_similar` | 68.48% | 68.48% | 65.25% | 68.48% | 52.32% | 65.25% | 55.56% |
| **MOH-ONEOF** | `very_similar` | 69.29% | 69.29% | 58.79% | 69.29% | 53.13% | 58.79% | 46.67% |
| **MOH-ITEMS** | `very_similar` | 82.22% | 82.22% | 82.22% | 82.22% | 78.99% | 82.22% | 78.99% |

### Group C — Local Phase 4 Pre-Checks *(pre-Mohammed synthetic checks)*

| Case ID | Expected | `v1` | `+T1` | `+T2` | `+T3` | `+T4` | `T1+2+3` | `T1-4` |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **EQ-REQ-ORDER** | `equivalent` | 99.90% | **100.00%** | 99.90% | 99.90% | 99.90% | **100.00%** | **100.00%** |
| **EQ-ANYOF-ORDER** | `equivalent` | 8.69% | 8.69% | **100.00%** | 8.69% | 0.00% | **100.00%** | **100.00%** |
| **EQ-ONEOF-ORDER** | `equivalent` | 30.51% | 30.51% | **100.00%** | 30.51% | 11.92% | **100.00%** | **100.00%** |
| **EQ-ALLOF-WRAP** | `equivalent` | 0.00% | 0.00% | **100.00%** | 0.00% | 0.00% | **100.00%** | **100.00%** |
| **EQ-DEF-RENAME** | `equivalent` | 23.23% | 23.23% | 23.23% | **100.00%** | 14.34% | **100.00%** | **100.00%** |
| **DIFF-MIN** *(5-prop)* | `very_similar` | 94.34% | 94.34% | 94.34% | 94.34% | 93.54% | 94.34% | 93.54% |
| **DIFF-TYPE** *(5-prop)* | `different_type` | 95.96% | 95.96% | 95.96% | 95.96% | 95.96% | 95.96% | 95.96% |
| **DIFF-PATTERN** *(5-prop)* | `different_constraint` | 97.58% | 97.58% | 97.58% | 97.58% | 96.77% | 97.58% | 96.77% |
| **DIFF-SAME-NAMES** *(5-prop)* | `low_overlap` | 52.32% | 52.32% | 52.32% | 52.32% | **32.93%** | 52.32% | **32.93%** |

---

## 4. Key Findings & Trade-Offs

1. **`+T1` (Unordered Array Sorting) — Clear Win, Zero Regressions:**
   Fixes `EQ-REQ-ORDER` (`99.90%` → `100.00%`) with zero impact on any other case.
2. **`+T2` (Combinator Normalization) — Major Win on Semantic Equivalents:**
   Fixes `EQ-ANYOF-ORDER` (`8.69%` → `100.00%`), `EQ-ONEOF-ORDER` (`30.51%` → `100.00%`), and `EQ-ALLOF-WRAP` (`0.00%` → `100.00%`). On `MOH-ANYOF`/`MOH-ONEOF`, removing `[idx]` drops the score slightly (`68.48%` → `65.25%`, `69.29%` → `58.79%`) because duplicate `*.type:present` tokens across branches collapse into a single `[*].type:present` token.
3. **`+T3` (Local `$ref` Resolution) — Major Win, Zero Regressions:**
   Fixes `CASE-03` (`11.92%` → `100.00%`) and `EQ-DEF-RENAME` (`23.23%` → `100.00%`) with zero impact on non-`$ref` cases. **Open question for team alignment before `v2`:** verify whether `address-inline` vs `address-ref` should score `100.00%` (same meaning) and how `T3` interacts with Menna's Blaze canonicalization output so we avoid double-resolving large recursive SchemaStore schemas.
4. **`+T4` (Trim Redundant Scalar `:present`) — Clear Trade-Off to Decide With Mohammed's New Cases:**
   - **Pros:** Cuts false overlap sharply on `DIFF-SAME-NAMES` (`52.32%` → **`32.93%`**) and pushes unrelated `CASE-11` down to **`0.00%`**.
   - **Cons:** Lowers small `very_similar` pairs (`CASE-10`: `92.73%` → `87.88%`, `CASE-04`: `74.95%` → `69.29%`, `MOH-ALLOF`: `78.18%` → `71.72%`).
5. **Pre-Release Safety Checks:** Every variant passed fixed `<= 100` char length, 2-run determinism, self-comparison = `100%`, changed `minimum`/`type`/`pattern` < `100%`, sanity guard, and frozen `v1` golden vector verification (`23` schemas, `15` pairs, `0` mismatches).

---

## 5. Next Steps (Blocked on Teammates Before Locking `compact-bbit-minhash-v2`)

- **Waiting on Mohammed:** New Phase 4 equivalent & different test cases (committed with expected results before scoring) to validate `T1+2+3` vs `T1-4` and check whether `DIFF-TYPE` / `DIFF-PATTERN` need stronger weighting.
- **Waiting on Menna:** Pinned vs `main` Blaze canonicalization table so we confirm which normalizations Blaze already handles across Drafts 3–2020-12.
- **Not started yet:** `compact-bbit-minhash-v2` release + golden vectors (PR 2) and cross-schema subschema comparison + LSH recall (PR 3 — waits for Almoaid's whole-schema review).

---

## Appendix: Raw Run Output

```text
============================================================================================================
PHASE 4: TOKEN & CANONICALIZATION ABLATIONS (compact-bbit-minhash-v1 FROZEN)
Repo Commit : 608f954
Blaze Commit: 4ae44feca874fa8476f52fbbbb07dd787bf17d9f
Seed        : 42
Command     : python docs/research/fingerprint-candidates/phase4_v2_ablation.py
============================================================================================================
[CHECK] Frozen v1 golden vectors: 23 schemas, 15 pairs — 0 mismatches

[Group A — Phase 2/3 Dataset (labelled-pairs.json)]
Case ID          | Expected       |      v1 |     +T1 |     +T2 |     +T3 |     +T4 |  T1+2+3 |    T1-4
-------------------------------------------------------------------------------------------------------
CASE-01          | identical      | 100.00% | 100.00% | 100.00% | 100.00% | 100.00% | 100.00% | 100.00%
CASE-02          | equivalent     | 100.00% | 100.00% | 100.00% | 100.00% | 100.00% | 100.00% | 100.00%
CASE-03          | equivalent     |  11.92% |  11.92% |  11.92% | 100.00% |   9.49% | 100.00% | 100.00%
CASE-04          | very_similar   |  74.95% |  74.95% |  74.95% |  74.95% |  69.29% |  74.95% |  69.29%
CASE-05          | similar        |  72.53% |  72.53% |  72.53% |  72.53% |  78.99% |  72.53% |  78.99%
CASE-06          | similar        |  64.44% |  64.44% |  64.44% |  64.44% |  66.87% |  64.44% |  66.87%
CASE-07          | very_similar   |  36.16% |  36.16% |  36.16% |  36.16% |  34.55% |  36.16% |  34.55%
CASE-08          | very_similar   |  78.18% |  78.18% |  78.18% |  78.18% |  74.14% |  78.18% |  74.14%
CASE-09          | unrelated      |   9.49% |   9.49% |   9.49% |   9.49% |   7.88% |   9.49% |   7.88%
CASE-10          | very_similar   |  92.73% |  92.73% |  92.73% |  92.73% |  87.88% |  92.73% |  87.88%
CASE-11          | unrelated      |   6.26% |   6.26% |   6.26% |   6.26% |   0.00% |   6.26% |   0.00%

[Group B — Mohammed Phase 3 Structural Pairs]
Case ID          | Expected       |      v1 |     +T1 |     +T2 |     +T3 |     +T4 |  T1+2+3 |    T1-4
-------------------------------------------------------------------------------------------------------
MOH-ALLOF        | very_similar   |  78.18% |  78.18% |  78.99% |  78.18% |  72.53% |  78.99% |  71.72%
MOH-ANYOF        | very_similar   |  68.48% |  68.48% |  65.25% |  68.48% |  52.32% |  65.25% |  55.56%
MOH-ONEOF        | very_similar   |  69.29% |  69.29% |  58.79% |  69.29% |  53.13% |  58.79% |  46.67%
MOH-ITEMS        | very_similar   |  82.22% |  82.22% |  82.22% |  82.22% |  78.99% |  82.22% |  78.99%

[Group C — Local Phase 4 Pre-Checks (pre-Mohammed)]
Case ID          | Expected       |      v1 |     +T1 |     +T2 |     +T3 |     +T4 |  T1+2+3 |    T1-4
-------------------------------------------------------------------------------------------------------
EQ-REQ-ORDER     | equivalent     |  99.90% | 100.00% |  99.90% |  99.90% |  99.90% | 100.00% | 100.00%
EQ-ANYOF-ORDER   | equivalent     |   8.69% |   8.69% | 100.00% |   8.69% |   0.00% | 100.00% | 100.00%
EQ-ONEOF-ORDER   | equivalent     |  30.51% |  30.51% | 100.00% |  30.51% |  11.92% | 100.00% | 100.00%
EQ-ALLOF-WRAP    | equivalent     |   0.00% |   0.00% | 100.00% |   0.00% |   0.00% | 100.00% | 100.00%
EQ-DEF-RENAME    | equivalent     |  23.23% |  23.23% |  23.23% | 100.00% |  14.34% | 100.00% | 100.00%
DIFF-MIN         | very_similar   |  94.34% |  94.34% |  94.34% |  94.34% |  93.54% |  94.34% |  93.54%
DIFF-TYPE        | different_type |  95.96% |  95.96% |  95.96% |  95.96% |  95.96% |  95.96% |  95.96%
DIFF-PATTERN     | different_constraint |  97.58% |  97.58% |  97.58% |  97.58% |  96.77% |  97.58% |  96.77%
DIFF-SAME-NAMES  | low_overlap    |  52.32% |  52.32% |  52.32% |  52.32% |  32.93% |  52.32% |  32.93%

[CHECK] Max fingerprint length across all variants & cases: 100 chars (limit: 100)
[CHECK] Determinism (2 runs), self-comparison == 100%, DIFF-* < 100%, and sanity guard: ALL PASSED
```
