# Folder pipeline CLI

The CLI scans a folder of JSON Schema files, fingerprints each file once, and compares the fingerprints of all pairs with one algorithm. It writes one JSON report and prints one timing line to stderr.

## Usage

```
jss --input <folder> --algorithm <name> [--granularity whole] [--canonicalize off] [--threshold <0-100>] [--output <file>] [--no-embed-schemas] [--repo-commit <text>] [--blaze-commit <text>]
```

Run it from this repository with:

```
dotnet run --project src/JsonSchemaSimilarity.Cli -- --input <folder> --algorithm <name>
```

Options:

- `--input`: folder to scan. Every `*.json` file is read from the folder and all subfolders. The option is required.
- `--algorithm`: `fake` or `minhash`. The option is required. An unknown name exits with code 2.
- `--granularity`: `whole` is the only supported value. `node` exits with code 2 and the message `not available yet`.
- `--canonicalize`: `off` is the only supported value. `on` exits with code 2 and the message `not available yet`.
- `--threshold`: a whole number from 0 to 100, default 80. Pairs with a score below the threshold are not written to the report.
- `--output`: path of the report file, default `pairs.json`.
- `--no-embed-schemas`: leaves the `schemaText` member out of the report.
- `--repo-commit`, `--blaze-commit`: free text that is copied into `run.repoCommit` and `run.blazeCommit`.

Exit codes:

- `0`: the run completed, even when some files failed.
- `2`: bad arguments, an unknown algorithm name, or an unsupported option value.

## Output format

The report is one JSON file with `formatVersion` 1, indented, LF line endings, invariant culture numbers, and no timestamps. The same input and options produce byte-identical output on every run.

Members:

- `run.algorithm`: the canonical name of the algorithm that ran.
- `run.granularity`: always `whole` for now.
- `run.canonicalize`: always `false` for now.
- `run.threshold`: the threshold used.
- `run.inputFolder`: the name of the input folder, not the full path.
- `run.fileCount`: the number of `*.json` files found.
- `run.fingerprintedCount`, `run.failedCount`: how many files produced a fingerprint or a failure entry.
- `run.comparedPairs`: the number of pairs the run examined.
- `run.incomparablePairs`: how many of those pairs the comparer reported as incompatible.
- `run.repoCommit`, `run.blazeCommit`: the option values, or null when the options were not given.
- `failures`: one entry with `id` and `reason` per failed file. A file that cannot be read gets the reason `could not read file`. A file that fails fingerprinting gets `fingerprinting failed: EmptyInput`. The run continues after failures.
- `schemas`: `id` and `fingerprintLength` per fingerprinted file. `fingerprintLength` is the length of the fingerprint text representation.
- `pairs`: `left`, `right`, `score`, sorted by score descending, then `left`, then `right` with ordinal comparison. Scores are rounded to 2 decimals. Ids are relative paths with forward slashes, sorted with ordinal comparison.
- `schemaText`: the raw file text for every id that appears in `pairs`. The member is left out with `--no-embed-schemas`.

Timings are printed to stderr only. The report never contains timings.

## Limits

- Every pair is compared. For N fingerprinted files the number of comparisons is N(N-1)/2, so most comparisons involve unrelated schemas for real datasets. There is no candidate generation yet. The pipeline calls an `ICandidateSelector`; the current `AllPairsCandidateSelector` returns every pair, and a candidate generation step can replace it later without changing the pipeline.
- `--granularity node` and `--canonicalize on` are not implemented yet.
- `schemaText` embeds the raw text of every paired file, so reports grow with the number and size of paired files. Use `--no-embed-schemas` when that is not needed.

## Notes

- The CLI holds a small algorithm catalog of its own. It duplicates the `AlgorithmRegistry` in the Api project because the CLI references Core only. The two should be unified later.
- The current MinHash fingerprinter maps bad JSON to the `EmptyInput` error, so files with bad JSON appear in `failures` with the reason `fingerprinting failed: EmptyInput`.
- MinHash is a worked example in this repository and the `fake` algorithm is a test double. Their scores are not research results about schema similarity.

## Example command

```
dotnet run --project src/JsonSchemaSimilarity.Cli -- --input docs/research/dataset/schemas --algorithm minhash --threshold 60 --output pairs.json
```
