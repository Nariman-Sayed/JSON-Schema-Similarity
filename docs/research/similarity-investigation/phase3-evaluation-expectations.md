# Phase 3 — Evaluation Expectations

These expectations are defined before evaluating the algorithm results to avoid judging the approaches based on their observed scores.

## 1. Evaluation rules

The evaluation must consider the following requirements:

1. **Exact equality:** Identical schemas must receive a similarity score of 100%.
2. **Canonical equality:** Schemas that become identical after the project's documented canonicalization process may receive 100%. This includes property-order differences. `$ref` and inline schemas may only receive 100% if reference resolution is explicitly part of canonicalization.
3. **Small constraint changes:** A small change such as `minimum: 0` to `minimum: 18` should score above 90%, but below 100%.
4. **Fingerprint length:** Every generated fingerprint must be no longer than 100 characters.
5. **Meaningful similarity:** Adding, removing, or renaming properties should reduce similarity compared with identical schemas.
6. **Unrelated schemas:** Unrelated schemas should receive substantially lower scores than related schemas.

## 2. Expected outcomes for labelled cases

| Case | Comparison | Expected relationship | Expected behaviour |
|---|---|---|---|
| CASE-01 | person-a vs identical copy | Identical | 100% |
| CASE-02 | person-a vs property-order variant | Equivalent | 100% after property-order normalization |
| CASE-03 | address-inline vs address-ref | Equivalent | High similarity; 100% only if reference resolution makes the canonical forms identical |
| CASE-04 | person-a vs minimum constraint added | Very similar | Above 90%, below 100% |
| CASE-05 | person-a vs email property added | Similar | High similarity, but below identical cases |
| CASE-06 | person-a vs age property removed | Similar | High similarity, but below identical cases |
| CASE-07 | person-a vs fullname property renamed | Very similar | High similarity, but below identical cases |
| CASE-08 | person age integer vs number | Very similar | High similarity, but below identical cases |
| CASE-09 | person vs product | Unrelated | Low similarity |
| CASE-10 | nested profile variants | Very similar | High similarity, but below identical cases |
| CASE-11 | product vs event | Unrelated | Low similarity |

## 3. Evaluation criteria

The approaches will be compared using:

- Ranking: whether more closely related pairs rank above less related pairs.
- Precision: the proportion of pairs classified as similar that are actually related.
- Recall: the proportion of genuinely related pairs successfully identified.
- Fingerprint length: whether the 100-character limit is respected.
- Case-level behaviour: whether the observed scores agree with the expected relationships above.

These expectations are evaluation criteria, not assumed results. Actual scores and any disagreements will be reported without changing the expectations to fit the results.