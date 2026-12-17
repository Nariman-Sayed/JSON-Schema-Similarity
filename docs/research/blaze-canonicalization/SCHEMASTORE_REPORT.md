# SchemaStore Canonicalization Report

## Test Summary

- Total unique schemas: 1,036
- Successful canonicalizations: 924 (89.2%)
- Failed canonicalizations: 112 (10.8%)
- Total CSV records across attempts: 1,314
- Duplicate records: 278

## Results by Draft and Output Type

The table below uses the last recorded result for each unique schema.

| Draft | Graph | Normalized | Failed |
|---|---:|---:|---:|
| Not specified | 0 | 0 | 19 |
| Unknown | 0 | 0 | 12 |
| Draft 4 | 3 | 0 | 1 |
| Draft 7 | 834 | 0 | 79 |
| Draft 2019-09 | 0 | 4 | 1 |
| Draft 2020-12 | 0 | 83 | 0 |
| **Total** | **837** | **87** | **112** |

Draft 2019-09 and Draft 2020-12 successful results were normalized
schema outputs, not numbered graph outputs. Thus, these successful
canonicalizations do not provide numbered graph outputs for
node-level hashing in this experiment.

## Dataset Source and Version

The Blaze evaluation used the official `SchemaStore/schemastore` repository, branch `master`, at commit `5e3e9063eb6dc7aec2bbe2cbbf851533610af7b7`, dated 2026-11-28. This snapshot contains 1,036 JSON schema files under `src/schemas/json`.

The earlier similarity-investigation inventory used the `MoaidHashem3/schemastore` fork, branch `master`, at commit `53521afb84d347132bc1daffcf5d1dfba5f6957b`, dated 2026-11-26. This snapshot contains 1,033 JSON schema files.

A direct comparison of the tracked JSON file lists at both commits confirmed that the three additional files in the Blaze snapshot are:

- `renovate-44.json`
- `renovate-global-schema-44.json`
- `renovate-inherited-schema-44.json`

No files from the earlier 1,033-file snapshot were missing from the later snapshot. Therefore, the difference of three schemas is explained by the different dataset snapshots used in the two evaluations.

All three additional schemas were eventually canonicalized successfully by Blaze. Their earlier failed attempts were followed by successful attempts, and their last recorded status is `Success` with output type `Graph`.

## Failure Categories

| Failure reason | Count | Percentage of failures |
|---|---:|---:|
| Top-level `$ref` with sibling keywords | 74 | 66.1% |
| Unknown base dialect | 19 | 17.0% |
| Timeout (60 seconds) | 12 | 10.7% |
| Invalid anchor | 6 | 5.4% |
| Other | 1 | 0.9% |
| **Total** | **112** | **100%** |

## Notes

- Results represent the last recorded status for each unique schema.
- The final retry run was manually interrupted after processing 75 of the 112 remaining failures. Therefore, this report uses the accumulated last recorded results, not a fully completed final retry.
- The failure log is an attempt-history record, not a final-failures-only list. It contains repeated entries from multiple attempts and three schemas that failed in an earlier attempt but later succeeded:
  - `renovate-44.json`
  - `renovate-global-schema-44.json`
  - `renovate-inherited-schema-44.json`

- The failure log contains 390 failure entries across 115 distinct schema names. Comparing these names with the latest CSV status shows that 112 schemas remain failed, while the three Renovate schemas listed above eventually succeeded.
- The 390 failure entries can be classified by their recorded error messages as follows: 227 top-level `$ref` errors, 96 timeouts, 45 unknown base dialect errors, and 22 other errors. These are attempt-level counts, not counts of unique schemas or final failures.
- All 112 schemas whose last recorded CSV result is `Failure` are represented in the failure log.

- `schemastore-final-failures.csv` contains one record for each of the 112 schemas whose latest CSV status is `Failure`, matched with its last recorded error message. The records were verified to have unique schema names and no missing error messages. Failure-category counts match the table above.
- Top-level `$ref` failures occur when Draft 7 or older schemas contain a top-level `$ref` alongside sibling keywords. Blaze rejects these cases to avoid introducing undefined behavior.
- Timeout failures exceeded the configured 60-second subprocess timeout.
- Unknown dialect and invalid anchor errors were reported by Blaze during canonicalization.
- The `Other` category contains one invalid URI reference in `vector.json`, reported as `SchemaKeywordError`.

## Output Files

- `schemastore-results.csv`: recorded test results.
- `schemastore-failures.txt`: failure logs and error messages.
- `schemastore-final-failures.csv`: one final failure record per schema, including its draft, failure category, and last recorded error message.
