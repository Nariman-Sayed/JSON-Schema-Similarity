# JSON Schema Similarity Evaluation Phase 2 


## 1. Introduction

The purpose of this evaluation is to investigate how effectively different approaches identify similar JSON Schemas.

The evaluation focuses on:

1. Building a small labelled dataset of schema pairs.
2. Establishing a Weighted Jaccard baseline.
3. Comparing fingerprinting approaches, including SHA-256, MinHash, and SimHash.
4. Measuring ranking quality and classification performance.
5. Investigating false positives and false negatives.
6. Evaluating Locality Sensitive Hashing (LSH) as a candidate-generation technique.


The evaluation distinguishes between similarity measurement and candidate generation:

- **Similarity measurement** estimates how closely two schemas are related.
- **Candidate generation** reduces the number of pairs that need expensive comparison.

---

## 2. Evaluation Dataset

The evaluation dataset contains 14 JSON Schemas and 11 labelled pairs.


The labelled relationships are:

| Label | Meaning |
|---|---|
| Identical | Same schema structure and content |
| Equivalent | Different representation but equivalent meaning |
| Very similar | Small structural or constraint differences |
| Similar | Meaningful but more noticeable differences |
| Unrelated | Different schema structures and purposes |

### 2.1 Labelled Cases

| Case | Schema A | Schema B | Expected relationship |
|---|---|---|---|
| CASE-01 | person-a | person-identical-copy | Identical |
| CASE-02 | person-a | person-property-order | Equivalent |
| CASE-03 | address-inline | address-ref | Equivalent |
| CASE-04 | person-a | person-age-minimum-18 | Very similar |
| CASE-05 | person-a | person-email-added | Similar |
| CASE-06 | person-a | person-age-removed | Similar |
| CASE-07 | person-a | person-fullname-renamed | Very similar |
| CASE-08 | person-a | person-age-number | Very similar |
| CASE-09 | person-a | product | Unrelated |
| CASE-10 | nested-profile-a | nested-profile-b | Very similar |
| CASE-11 | product | event | Unrelated |

### 2.2 Initial Hypotheses

Before examining the algorithm results, the following relationships were expected:

- Identical copies should receive the highest possible similarity.
- Property ordering should not affect similarity.
- Inline definitions and equivalent `$ref` definitions should be treated as equivalent.
- Adding or removing an optional property should produce a moderate similarity reduction.
- Changing a property name should reduce similarity but preserve some structural similarity.
- Changing a property's type should reduce similarity without necessarily making the schemas unrelated.
- Schemas describing different concepts, such as a person and a product, should receive low similarity.


---

## 3. Weighted Jaccard Baseline
This was invstigated in details in phase 1
### 3.1 Implementation

The baseline implementation extracts three feature sets from each JSON Schema:

1. **Nodes:** Schema types and structural paths.
2. **Edges:** Parent-child relationships between schema elements.
3. **Constraints:** Restrictions such as minimum, maximum, required properties, and formats.

The similarity of each feature set is calculated using Jaccard similarity:

$$
J(A,B)=\frac{|A\cap B|}{|A\cup B|}
$$
The final score combines the three components:

$$
S(A,B)=0.5J_{nodes}+0.3J_{edges}+0.2J_{constraints}
$$

When both schemas have no constraints, the weights are redistributed between nodes and edges.

The result is expressed as a percentage between 0 and 100.

### 3.2 Implementation Structure

The implementation is organized into:

- `src/evaluation/jaccard.js`: Feature extraction and similarity calculation.
- `src/evaluation/run-evaluation.js`: Runs the evaluation dataset.
- `results/jaccard-results.json`: Stores the generated similarity scores.

The implementation was executed successfully using:

```bash
npm run evaluate:jaccard
```

### 3.3 Jaccard Results

| Case | Expected | Similarity |
|---|---|---:|
| CASE-01 | Identical | 100.00 |
| CASE-02 | Equivalent | 100.00 |
| CASE-03 | Equivalent | 9.45 |
| CASE-04 | Very similar | 90.00 |
| CASE-05 | Similar | 65.71 |
| CASE-06 | Similar | 65.00 |
| CASE-07 | Very similar | 31.43 |
| CASE-08 | Very similar | 71.33 |
| CASE-09 | Unrelated | 4.55 |
| CASE-10 | Very similar | 90.00 |
| CASE-11 | Unrelated | 3.33 |

### 3.4 Observations

The baseline correctly identifies identical schemas and property reordering, both receiving 100%.

It also assigns high scores to several small schema modifications.

However, two important weaknesses appear:

**Inline versus `$ref`:**

CASE-03 receives only 9.45%, despite the schemas being labelled equivalent. The current implementation does not resolve references, so it compares their different representations instead of their underlying structures.

**Property renaming:**

CASE-07 receives 31.43%. The implementation uses absolute property paths in its extracted features. Renaming a property therefore changes multiple features, even though much of the underlying structure remains unchanged.

Other limitations include:

- Limited coverage of JSON Schema keywords.
- No comprehensive handling of `allOf`, `anyOf`, or `oneOf`.
- Limited support for `patternProperties`.
- Potential double-counting of property and child-node information.
- No complete semantic normalization of references and definitions.

The baseline is useful for experimentation but should not be considered a complete JSON Schema similarity solution.

---

## 4. Classification Metrics

The evaluation also measures how effectively similarity scores distinguish related and unrelated schemas.

For this experiment, all labels except `unrelated` are treated as positive examples.

The classification metrics are:

$$
Precision=\frac{TP}{TP+FP}
$$

$$
Recall=\frac{TP}{TP+FN}
$$

$$
F1=2\cdot\frac{Precision\cdot Recall}{Precision+Recall}
$$

$$
Accuracy=\frac{TP+TN}{TP+TN+FP+FN}
$$
Multiple thresholds were tested to understand how the classification results change.

### 4.1 Weighted Jaccard Classification

| Threshold | Precision | Recall | F1 | Accuracy |
|---:|---:|---:|---:|---:|
| 10% | 100% | 88.89% | 94.12% | 90.91% |
| 20% | 100% | 88.89% | 94.12% | 90.91% |
| 30% | 100% | 88.89% | 94.12% | 90.91% |
| 40% | 100% | 77.78% | 87.50% | 81.82% |
| 50% | 100% | 77.78% | 87.50% | 81.82% |
| 60% | 100% | 77.78% | 87.50% | 81.82% |
| 70% | 100% | 55.56% | 71.43% | 63.64% |
| 80% | 100% | 44.44% | 61.54% | 54.55% |
| 90% | 100% | 44.44% | 61.54% | 54.55% |

The best observed F1 score is 94.12%, achieved at thresholds of 10%, 20%, and 30%.

At these thresholds, CASE-03 is the only missed related pair. Its score is 9.45%, which is below all three thresholds.

The low score is explained by the implementation's inability to resolve `$ref` references.

Increasing the threshold also causes additional related cases to be missed, particularly the renamed-property case.

A 30% threshold is a reasonable exploratory operating point for this dataset, but it should not be treated as a generally optimal threshold.

---

## 5. Ranking Evaluation

Classification evaluates whether a pair is related or unrelated. However, it does not measure whether an algorithm ranks different degrees of similarity correctly.

To evaluate ranking quality, two correlation metrics were used:

- **Spearman's rank correlation:** Measures the relationship between the expected and predicted rankings, accounting for tied ranks.
- **Kendall's tau-b:** Measures agreement between pairs of rankings while accounting for ties.

The expected relationship labels are mapped to ordinal values:

| Relationship | Rank |
|---|---:|
| Unrelated | 0 |
| Similar | 1 |
| Very similar | 2 |
| Equivalent | 3 |
| Identical | 4 |

### 5.1 Weighted Jaccard Ranking Results

| Metric | Result |
|---|---:|
| Spearman | 0.6849 |
| Kendall | 0.5873 |

These results indicate a positive relationship between the expected similarity ranking and the baseline's predicted ranking.

However, the poor results for inline/reference equivalence and property renaming reduce its ranking quality.

---

## 6. Fingerprinting Algorithm Comparison

From eyad's report, he investigated several fingerprinting approaches:

- SHA-256
- MinHash with 64 and 128 hash functions
- SimHash with 64 and 128 bits

The following results were supplied in his fingerprinting report.

### 6.1 Performance Benchmarks


| Algorithm | Stored Size | Generation Time (μs) | Pairwise Comparison (ns) |
|---|---:|---:|---:|
| SHA-256 | 64 hex characters / 32 raw bytes | 2.94 | 56.15 |
| MinHash-64 | 256 bytes | 131.05 | 3487.91 |
| MinHash-128 | 512 bytes | 256.36 | 7546.28 |
| SimHash-64 | 8 bytes | 71.16 | 191.01 |
| SimHash-128 | 16 bytes | 125.79 | 187.22 |



The results suggest that SHA-256 is very inexpensive for exact equality checks.

SimHash requires less storage and has lower reported comparison times than MinHash. MinHash requires more storage and computation but provides a different similarity-estimation approach.

The measurements should be interpreted in the context of the reported implementation and environment.

### 6.2 Fingerprinting Similarity Results


| Relationship | SHA-256 | MinHash-128 | SimHash-128 |
|---|---:|---:|---:|
| Identical schemas | 100 | 100 | 100 |
| Property reordering | 100 | 100 | 100 |
| Inline vs `$ref` | 0 | 26 | 67 |
| Minimum constraint added | 0 | 92 | 91 |
| Email property added | 0 | 59 | 85 |
| Age property removed | 0 | 74 | 84 |
| Property renamed | 0 | 61 | 73 |
| Integer changed to number | 0 | 77 | 91 |
| Person vs product | 0 | 12 | 60 |
| Nested constraint added | 0 | 91 | 84 |
| Product vs event | 0 | 9 | 50 |

SHA-256 only recognizes exact matches. Any changed schema produces a different hash, even if the schemas are structurally similar.

MinHash produces relatively low scores for unrelated schemas and higher scores for several related modifications.

SimHash assigns relatively high scores even to unrelated schemas. This suggests that its similarity scores need more careful threshold calibration for this dataset.

### 6.3 Cross-Algorithm Ranking Results

All three similarity approaches were evaluated against the same 11 labelled pairs.

| Algorithm | Spearman | Kendall |
|---|---:|---:|
| Weighted Jaccard | 0.6849 | 0.5873 |
| MinHash-128 | **0.7115** | **0.6220** |
| SimHash-128 | 0.6440 | 0.5316 |

MinHash-128 achieves the highest ranking correlation according to both metrics.

Its results suggest that it better preserves the expected ordering of schema relationships in this dataset.

Weighted Jaccard performs slightly below MinHash, while SimHash achieves the lowest ranking correlation of the three.

The differences are relatively modest, and the limited dataset size means they should be treated as preliminary findings.

SHA-256 is excluded from this ranking comparison because it is an exact-equality fingerprint rather than a graded similarity measure.

### 6.4 Cross-Algorithm Classification Results

The following table shows the best observed F1 result for each approach across the tested thresholds.

| Algorithm | Threshold | Precision | Recall | F1 | Accuracy |
|---|---:|---:|---:|---:|---:|
| Weighted Jaccard | 10–30% | 100% | 88.89% | 94.12% | 90.91% |
| MinHash-128 | 20% | 100% | 100% | 100% | 100% |
| SimHash-128 | 70% | 100% | 88.89% | 94.12% | 90.91% |

MinHash-128 achieved a perfect classification result at a 20% threshold on the current dataset.

At this threshold, all nine related pairs were classified as related, and both unrelated pairs were classified as unrelated.

However, this result should not be interpreted as proof of perfect generalization. The threshold was selected after examining the scores, and the evaluation includes only 11 labelled pairs.

SimHash required a higher threshold because of its higher similarity scores for unrelated schemas.

At a 70% threshold, SimHash correctly excluded both unrelated pairs but missed the inline/reference equivalent pair.

Weighted Jaccard also correctly excluded the two unrelated pairs, but missed the inline/reference case at its best-performing thresholds.

### 6.5 Classification Trade offs

**Weighted Jaccard**

- Strong results for identical schemas and property reordering.
- Reasonable performance for small structural modifications.
- Weakness with property renaming and unresolved references.
- High precision at low thresholds, but recall decreases as the threshold increases.

**MinHash-128**

- Highest ranking correlation in this experiment.
- Correctly identifies the inline/reference pair at a 20% threshold.
- Produces relatively low scores for the two unrelated examples.
- Its threshold results are promising, but require testing on a larger dataset.

**SimHash-128**

- Captures several structural modifications with high similarity scores.
- Has a relatively high score floor for unrelated schemas.
- Requires a higher classification threshold.
- At 70%, it achieves 100% precision and 88.89% recall on the current dataset.

**SHA-256**

- Very effective for exact duplicate detection.
- Cannot measure partial similarity.
- Best used as an inexpensive exact-match check before more advanced comparisons.

---

## 7. LSH Candidate Grouping Evaluation

### 7.1 Purpose

Comparing every schema pair becomes expensive as the number of schemas increases.

For a dataset containing \(n\) schemas, the total number of unique pairs is:

$$
N=\frac{n(n-1)}{2}
$$


For 14 schemas:

$$
N=\frac{14\cdot13}{2}=91
$$


LSH can reduce the number of comparisons by generating likely candidate pairs before applying a more expensive similarity calculation.

### 7.2 Configuration

The evaluated configuration used:

- MinHash with 128 hash values.
- 16 bands.
- 8 rows per band.

The total number of hash values is:

$$
16\cdot8=128
$$


The probability that two schemas become candidates is:

$$
P(candidate)=1-(1-s^r)^b
$$


Where:

- \(s\) is the estimated similarity.
- \(r\) is the number of rows per band.
- \(b\) is the number of bands.

With 16 bands and 8 rows:

- Highly similar schemas have a high probability of becoming candidates.
- Low similarity schemas have a lower probability of becoming candidates.

The reported collision probability at similarity 0.9 is approximately 99.9%, while at similarity 0.1 it is approximately 0.000016%.

These are theoretical probabilities under the MinHash/LSH model, not measured recall on the evaluation dataset.

### 7.3 Candidate Generation Results

| Measurement | Result |
|---|---:|
| Total schemas | 14 |
| Total possible pairs | 91 |
| Candidate pairs retained | 13 |
| Comparisons avoided | 78 |
| Comparison reduction | 85.71% |

The reduction is calculated as:

$$
Reduction=\frac{91-13}{91}\times100
$$


$$
Reduction\approx85.71\%
$$


### 7.4 Candidate Evaluation

The 13 retained candidates included:

1. nested-profile-a ↔ nested-profile-b
2. person-a ↔ person-age-minimum-18
3. person-a ↔ person-age-number
4. person-a ↔ person-email-added
5. person-a ↔ person-identical-copy
6. person-a ↔ person-property-order
7. person-age-minimum-18 ↔ person-identical-copy
8. person-age-minimum-18 ↔ person-property-order
9. person-age-number ↔ person-identical-copy
10. person-age-number ↔ person-property-order
11. person-email-added ↔ person-identical-copy
12. person-email-added ↔ person-property-order
13. person-identical-copy ↔ person-property-order

Of the nine labelled related pairs:

- Six were retained.
- Three were missed.

Therefore:

$$
Recall=\frac{6}{9}\times100=66.67\%
$$


Both labelled unrelated pairs were excluded, giving a 100% rejection rate on the two labelled negative examples.

However, seven retained candidates were not part of the labelled evaluation set. They are unlabelled pairs, not confirmed false positives.

### 7.5 Missed Candidates

The following labelled related pairs were missed:

| Case | Relationship | MinHash Score | Reason for concern |
|---|---|---:|---|
| CASE-03 | Inline vs `$ref` | 26 | Different representations |
| CASE-06 | Age property removed | 74 | Structural change |
| CASE-07 | Property renamed | 61 | Property-name change |

These results show that candidate generation can miss meaningful relationships even when the underlying similarity approach can assign them a moderate or high score.

### 7.6 Interpretation

LSH reduced the number of comparisons by 85.71%, but only retained 66.67% of the labelled related pairs.

This illustrates the main trade off:

- Fewer candidate comparisons improve scalability.
- More aggressive candidate filtering can cause relevant schema pairs to be missed.

LSH should therefore be treated as a candidate generation optimization rather than the final similarity classifier.

For a production system, candidate recall may be more important than reducing the number of comparisons as much as possible.

The candidate generation threshold and banding configuration should be calibrated against a larger labelled dataset.



## 8. Limitations

The current evaluation has several limitations:

1. **Small dataset:** Only 11 labelled pairs were used for the classification and ranking evaluation.
2. **Limited negative examples:** Only two labelled unrelated pairs are available.
3. **Threshold selection:** The best thresholds were selected from the same dataset used for evaluation, so the reported results may be optimistic.

4. **External fingerprinting measurements:** MinHash and SimHash results were supplied by Eyad rather than independently benchmarked in this evaluation.

5. **Unlabelled LSH candidates:** Seven retained candidates were not included in the labelled dataset, so their correctness cannot be determined.


---


## 9. Replicate the experiments

The JavaScript evaluation scripts are organized as follows:

```text
src/
└── evaluation/
    ├── jaccard.js
    ├── run-evaluation.js
    ├── metrics.js
    ├── run-metrics.js
    └── run-lsh-evaluation.js
```

The cross-algorithm comparison script is:

```text
src/evaluation/run-cross-algorithm.js
```

Generated result files:

```text
results/
├── jaccard-results.json
├── evaluation-metrics.json
├── lsh-evaluation.json
└── cross-algorithm-comparison.json
```

Available commands:

```bash
npm run evaluate:jaccard
npm run evaluate:metrics
npm run evaluate:lsh
npm run evaluate:compare
```

The commands reproduce the JavaScript baseline, its metrics, the candidate grouping evaluation, and the cross algorithm comparison using the supplied fingerprinting scores.
