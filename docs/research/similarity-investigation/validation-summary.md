# SchemaStore Validation Summary

## Tool

- Validator: Sourcemeta JSON Schema CLI
- Version: 17.3.3
- Validation command: `jsonschema metaschema`
- Validation target: SchemaStore JSON schemas

## Direct Validation

- Files validated: 1,014
- Passed: 1,014
- Failed due to missing default dialect: 19

The 19 files did not declare `$schema` and consisted of reference-only wrappers.

## Reference-Only Wrapper Testing

All 19 wrappers were tested using explicit default dialects:

| Dialect | Passed | Failed |
|---|---:|---:|
| Draft 7 | 19 | 0 |
| Draft 2020-12 | 19 | 0 |

These results establish compatibility with both tested dialects, not the original intended dialect.

## External Reference Testing

- Unique external targets: 18
- Successfully validated: 17
- Unavailable: 1

### Additional Findings

- Databricks schema passed under Draft 2019-09 and Draft 2020-12.
- Semgrep's YAML-formatted JSON Schema passed validation.
- Taskfile schema downloaded successfully after an initial timeout and passed validation.
- NeoLoad's referenced URL returned HTTP 404.

## Limitations

- Passing metaschema validation does not prove that a schema correctly represents its intended application.
- External references may change over time.
- The NeoLoad reference remains unresolved.
- No original SchemaStore files were modified during these tests.

## Final Full-Dataset Validation

The complete SchemaStore dataset was validated using Sourcemeta JSON Schema CLI v17.3.3.

Command:

`jsonschema metaschema <schema-directory> --default-dialect https://json-schema.org/draft-07/schema --continue`

Results:

| Metric | Result |
|---|---:|
| Total schemas | 1,033 |
| Passed | 1,033 |
| Failed | 0 |
| Success rate | 100% |

The explicit default dialect was used only when a schema did not declare `$schema`.

All 1,033 files passed metaschema validation. This establishes structural compatibility with their applicable metaschemas, but does not establish semantic correctness or application-level behavior.
