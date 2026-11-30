# SchemaStore Canonicalization Report

## Test Summary

- Total unique schemas: 1,036
- Successful canonicalizations: 924 (89.2%)
- Failed canonicalizations: 112 (10.8%)
- Total CSV records across attempts: 1,314
- Duplicate records: 278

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

- Results represent the latest recorded status for each unique schema.
- The final retry run was manually interrupted after processing 75 of the 112 remaining failures. Therefore, this report uses the accumulated latest recorded results, not a fully completed final retry.
- Top-level `$ref` failures occur when Draft 7 or older schemas contain a top-level `$ref` alongside sibling keywords. Blaze rejects these cases to avoid introducing undefined behavior.
- Timeout failures exceeded the configured 60-second subprocess timeout.
- Unknown dialect and invalid anchor errors were reported by Blaze during canonicalization.
- The `Other` category contains one failure not matching the identified categories.

## Output Files

- `schemastore-results.csv`: recorded test results.
- `schemastore-failures.txt`: failure logs and error messages.
