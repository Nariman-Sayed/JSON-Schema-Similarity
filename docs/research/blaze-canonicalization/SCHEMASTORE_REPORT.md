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

The Blaze run used a local SchemaStore source directory. The recorded
input paths in `schemastore-failures.txt` point to:

`/home/vip/blaze/phase3-data/schemastore-source/src/schemas/json/`

However, the exact SchemaStore Git revision, branch, and checkout date
used for this run were not recorded in the available artifacts. The
source directory itself is not included in the repository artifacts
available for this investigation.

A separate historical inventory documents 1,033 JSON schemas from the
`MoaidHashem3/schemastore` fork, branch `master`, at commit
`53521afb84d347132bc1daffcf5d1dfba5f6957b`, dated 2026-11-26.

The Blaze results CSV contains 1,036 unique schema names. The available
artifacts do not establish whether the two runs used the same dataset
snapshot or explain the difference of three schemas. The difference
should not be attributed to a specific cause without comparing the
original source datasets.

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
- All 112 schemas whose last recorded CSV result is `Failure` are represented in the failure log.
- Top-level `$ref` failures occur when Draft 7 or older schemas contain a top-level `$ref` alongside sibling keywords. Blaze rejects these cases to avoid introducing undefined behavior.
- Timeout failures exceeded the configured 60-second subprocess timeout.
- Unknown dialect and invalid anchor errors were reported by Blaze during canonicalization.
- The `Other` category contains one failure not matching the identified categories.

## Output Files

- `schemastore-results.csv`: recorded test results.
- `schemastore-failures.txt`: failure logs and error messages.
