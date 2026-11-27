# Phase 3 — Dataset Preparation and Evaluation Report

## 1. Introduction

The purpose of Phase 3 was to evaluate the JSON Schema similarity approaches using both a controlled dataset and a larger real-world dataset.

The evaluation focused on:

- Preparing and validating a real-world JSON Schema dataset.
- Comparing Weighted Jaccard, MinHash-128, and SimHash-128.
- Evaluating ranking quality against labelled examples.
- Measuring the effectiveness of MinHash LSH candidate generation.
- Reviewing highly ranked SchemaStore pairs manually.

## 2. Dataset Preparation

### 2.1 Controlled Dataset

The controlled evaluation dataset contains 11 labelled schema pairs covering different similarity scenarios, including:

- Identical schemas.
- Property-order changes.
- Reference-based versus inline structures.
- Constraint modifications.
- Property additions and removals.
- Property renaming.
- Type changes.
- Nested structures.
- Unrelated schemas.

Expected outcomes were established before interpreting the evaluation results. These expectations provided a reference for examining whether the algorithms ranked similar and unrelated schemas appropriately.

### 2.2 SchemaStore Dataset

A fork of the SchemaStore repository was used as the real-world dataset.

Repository information:

| Item | Value |
|---|---|
| Original repository | https://github.com/SchemaStore/schemastore |
| Fork | https://github.com/MoaidHashem3/schemastore |
| Branch | master |
| Recorded upstream commit | `53521afb84d347132bc1daffcf5d1dfba5f6957b` |
| Commit date | 2026-11-26 |
| Licence | Apache License 2.0 |
| Dataset directory | `src/schemas/json` |

The dataset contains 1,033 JSON files.

The declared JSON Schema draft distribution was:

| Draft | Number of files |
|---|---:|
| Draft 7 | 921 |
| Draft 2020-12 | 84 |
| No `$schema` declaration | 19 |
| Draft 2019-09 | 5 |
| Draft 4 | 4 |
| **Total** | **1,033** |

The 19 files without a `$schema` declaration were investigated separately. They were reference-wrapper schemas and were not automatically considered invalid.

## 3. Schema Validation

All 1,033 local SchemaStore files were validated using the `@sourcemeta/jsonschema` CLI, version 17.3.3.

The final validation used an explicit default Draft 7 dialect for schemas without a declared dialect.

| Validation result | Count |
|---|---:|
| Total schemas | 1,033 |
| Passed | 1,033 |
| Failed | 0 |

Therefore, no local SchemaStore schemas required correction.

The 19 schemas without a declared dialect were also tested using explicit Draft 7 and Draft 2020-12 defaults. All passed these compatibility checks.

An external-reference investigation identified one unavailable external target associated with NeoLoad. This was recorded as an external availability issue rather than a failure of the local SchemaStore schema.

No local schema modifications were necessary, so the original dataset was preserved.

## 4. Evaluation Approaches

Three similarity approaches were evaluated:

1. **Weighted Jaccard:** The existing JavaScript baseline compares extracted schema nodes, edges, and constraints. The weights are 0.5, 0.3, and 0.2 respectively, with weight renormalization when both schemas have no constraints.
2. **MinHash-128:** Uses 128 hash permutations to estimate similarity between token sets.
3. **SimHash-128:** Uses a 128-bit fingerprint and Hamming distance to estimate similarity.

The MinHash, SimHash, and LSH implementations were reused from the fingerprinting prototype developed by another project team member. Their implementations were not rewritten as part of this evaluation.

## 5. Controlled Dataset Results

### 5.1 Ranking Correlation

The ranking quality of each approach was compared against the labelled-pair expectations.

| Approach | Spearman correlation | Kendall correlation |
|---|---:|---:|
| Weighted Jaccard | 0.6849 | 0.5873 |
| MinHash-128 | **0.7115** | **0.6220** |
| SimHash-128 | 0.6440 | 0.5316 |

MinHash-128 achieved the highest Spearman and Kendall correlation among the three approaches on the controlled dataset.

### 5.2 Classification Metrics

The following results represent the best observed threshold configurations on the 11 labelled pairs.

| Approach | Threshold | Precision | Recall | F1-score | Accuracy |
|---|---:|---:|---:|---:|---:|
| Weighted Jaccard | 10–30% | 100% | 88.89% | 94.12% | 90.91% |
| MinHash-128 | 20% | 100% | 100% | 100% | 100% |
| SimHash-128 | 60% | 90% | 100% | 94.74% | 90.91% |

MinHash-128 achieved the strongest classification results on the controlled labelled pairs.

However, these results are based on only 11 examples. They should not be interpreted as a guarantee of equivalent performance on all real-world schemas.

## 6. LSH Candidate Generation

MinHash LSH was evaluated using:

- 128 MinHash permutations.
- 16 bands.
- 8 rows per band.

On the controlled dataset, the experiment used 14 schemas, producing 91 possible unique pairs.

The results were:

| Metric | Result |
|---|---:|
| Possible pairs | 91 |
| Candidate pairs | 13 |
| Comparisons avoided | 78 |
| Comparison reduction | 85.71% |
| Candidate recall on labelled positive pairs | 66.67% |
| Rejection of labelled unrelated pairs | 100% |

Three labelled positive pairs were missed by candidate generation: CASE-03, CASE-06, and CASE-07.

These results demonstrate that LSH can substantially reduce comparisons, but candidate filtering can also exclude genuinely similar pairs.

## 7. SchemaStore Evaluation

### 7.1 Exhaustive Comparison

The SchemaStore evaluation included all 1,033 schemas.

The number of unique possible pairs was:

$
\frac{1033 \times 1032}{2} = 533,028
$

All three approaches were used to compare every unique pair.

The comparison completed in approximately 107.39 seconds.

| Metric | Result |
|---|---:|
| Number of schemas | 1,033 |
| Total unique pairs | 533,028 |
| Comparison time | 107.39 seconds |
| Weighted Jaccard highest score | 100% |
| MinHash-128 highest score | 100% |
| SimHash-128 highest score | 100% |

A 100% score indicates that at least one pair received the maximum score from the respective approach. It does not establish that the algorithms have equivalent ranking quality.

### 7.2 SchemaStore LSH Results

MinHash LSH was also applied to the SchemaStore dataset using 128 permutations, 16 bands, and 8 rows per band.

| Metric | Result |
|---|---:|
| Total possible pairs | 533,028 |
| LSH candidate pairs | 3,507 |
| Comparisons avoided | 529,521 |
| Comparison reduction | 99.34% |

The candidate-generation process retained 3,507 pairs out of the 533,028 possible pairs, representing a potential comparison reduction of 99.34%.

The exhaustive similarity evaluation and LSH candidate-generation experiment were performed separately. Therefore, the comparison reduction represents the potential savings if LSH were used to filter pairs before similarity scoring; it does not mean that the exhaustive evaluation itself avoided these comparisons.

The SchemaStore dataset does not contain ground-truth labels for all possible pairs. Therefore, the 99.34% reduction measures computational savings, not recall or overall similarity-detection accuracy.

### 7.3 Manual Review

The top 20 pairs from each of the three approaches were selected for manual inspection.

After removing duplicate pairs appearing in multiple rankings, the combined review dataset contained 40 unique pairs.

Two reviewers will independently assess each pair based on its schema structure and intended purpose.

The review will be used to calculate:

- Precision@20 for each approach.
- Agreement between the two reviewers.
- Disagreements requiring further inspection.

**Status:** Pending completion of independent reviews.

The final reviewer results will be added to this section.

## 8. Discussion

The controlled evaluation indicates that MinHash-128 achieved the strongest ranking correlation and classification results among the three tested approaches.

Weighted Jaccard also achieved high precision at lower thresholds, while SimHash-128 demonstrated competitive classification performance at its selected threshold.

The SchemaStore experiment demonstrates that the approaches can be applied to a considerably larger dataset containing 1,033 schemas and more than half a million possible pairs.

The LSH experiment reduced the number of candidate comparisons by 99.34% on SchemaStore. However, the controlled evaluation also showed that LSH can miss relevant pairs. This trade-off should be considered when selecting candidate-generation parameters.

Manual inspection is necessary to provide additional evidence about the quality of highly ranked real-world schema pairs.



