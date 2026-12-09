# Phase 3 — Evaluation Expectations

These criteria define how the follow-up evaluation will be judged. The initial exploratory results were already generated; the numerical targets below are used for subsequent comparisons and must not be described as having been preregistered before those earlier runs.

## 1. Three acceptance rules

The fingerprinting approaches are assessed against the following three rules:

1. **Compact fingerprint length:** Every serialized fingerprint in the compact-format experiment must be no longer than 100 characters. Weighted Jaccard is a direct feature-set comparison and has no fingerprint string; conventional MinHash/SimHash signatures should be reported in their native storage sizes unless a compact encoding is specifically being tested.
2. **Exact-match rule:** A score of 100% is reserved for exact equality of the representation being compared. If an approach uses documented canonicalization, equality means that the canonical outputs are exactly equal. Property-order variants may therefore receive 100% when key-order normalization produces identical canonical outputs. A `$ref` schema and an inline schema may receive 100% only when the documented canonicalization explicitly resolves the reference and produces exactly equal canonical outputs. Without that reference resolution, they must not be assumed to be exact matches.
3. **Small constraint change:** The controlled `minimum: 0` versus `minimum: 18` pair should score above 90% and below 100%. A score of 100% would fail to distinguish the changed constraint; a score of 90% or lower would fail this specific sensitivity target.

These are evaluation targets, not assumed outcomes. Any approach that does not meet a rule must be reported as such rather than adjusted after seeing the result.

## 2. Expected outcomes for labelled cases

| Case | Comparison | Expected relationship | Expected behaviour |
|---|---|---|---|
| CASE-01 | person-a vs identical copy | Identical | 100% |
| CASE-02 | person-a vs property-order variant | Equivalent | 100% only if the approach's documented canonicalization makes the compared representations exactly equal |
| CASE-03 | address-inline vs address-ref | Equivalent | High similarity; 100% only if reference resolution is explicitly performed and the canonical outputs are exactly equal |
| CASE-04 | person-a vs minimum constraint added | Very similar | Above 90%, below 100% |
| CASE-05 | person-a vs email property added | Similar | High similarity, but below identical cases |
| CASE-06 | person-a vs age property removed | Similar | High similarity, but below identical cases |
| CASE-07 | person-a vs fullname property renamed | Very similar | High similarity, but below identical cases |
| CASE-08 | person age integer vs number | Very similar | High similarity, but below identical cases |
| CASE-09 | person vs product | Unrelated | Low similarity |
| CASE-10 | nested profile variants | Very similar | High similarity, but below identical cases |
| CASE-11 | product vs event | Unrelated | Low similarity |

## 3. Numerical evaluation criteria

For the follow-up evaluation, **very good classification performance** is defined as all of the following on held-out labelled pairs:

- Precision of at least 90%.
- Recall of at least 90%.
- F1-score of at least 90%.

Precision and recall must both be reported; a high value for one does not compensate for a low value for the other.

For LSH candidate generation, the target is at least 90% recall on a labelled positive subset. Comparison reduction must be reported separately and must not be used as a substitute for recall.

Ranking correlations (Spearman and Kendall) should be reported as continuous measurements. Because the current labelled dataset contains only 11 pairs, no hard ranking-correlation pass threshold is imposed.

## 4. Threshold selection and test protocol

A threshold must not be selected and evaluated on the same observations without qualification.

For the current 11-pair dataset, use leave-one-out cross-validation (LOOCV): for each fold, select the threshold using the other 10 pairs, then evaluate the held-out pair. Report the resulting pooled precision, recall, F1-score, and accuracy, as well as the fold-specific thresholds.

Any in-sample threshold sweep may be shown as exploratory analysis, but it must not be presented as an independent test result.

## 5. Evaluation dimensions

The approaches will be compared using:

- Ranking: whether more closely related pairs rank above less related pairs.
- Precision, recall, and F1-score on held-out pairs.
- Fingerprint length and compliance with the 100-character limit.
- Case-level behaviour against the expected relationships above.
- LSH candidate recall and comparison reduction as separate measures.

Actual scores and disagreements with these expectations will be reported without changing the criteria to fit the results.
