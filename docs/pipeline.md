# Folder pipeline CLI

The CLI scans a folder of JSON Schema files, optionally canonicalizes each file with Blaze, fingerprints each unit once, and compares the fingerprints of all pairs with one algorithm. It writes one JSON report and prints one timing line to stderr.

A unit is one file in `whole` mode, or one canonical node in `node` mode.

## Usage

```
jss --input <folder> --algorithm <name> [--granularity whole|node] [--canonicalize on|off] [--blaze-path <file>] [--threshold <0-100>] [--output <file>] [--no-embed-schemas] [--repo-commit <text>] [--blaze-commit <text>]
```

Run it from this repository with:

```
dotnet run --project src/JsonSchemaSimilarity.Cli -- --input <folder> --algorithm <name>
```

Options:

- `--input`: folder to scan. Every `*.json` file is read from the folder and all subfolders. The option is required.
- `--algorithm`: `fake`, `minhash`, or `compact`. The option is required. An unknown name exits with code 2.
- `--granularity`: `whole` (default) or `node`. `node` needs `--canonicalize on` and exits with code 2 otherwise.
- `--canonicalize`: `off` (default) or `on`. `on` needs `--blaze-path` or the `JSS_BLAZE_PATH` environment variable and exits with code 2 when neither is set.
- `--blaze-path`: path of the Blaze `canonicalize` executable. The option wins over `JSS_BLAZE_PATH`.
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
- `run.granularity`: `whole` or `node`.
- `run.canonicalize`: whether Blaze canonicalization ran.
- `run.threshold`: the threshold used.
- `run.inputFolder`: the name of the input folder, not the full path.
- `run.fileCount`: the number of `*.json` files found.
- `run.fingerprintedCount`, `run.failedCount`: how many units produced a fingerprint or a failure entry. In `node` mode a unit is one node, so `fingerprintedCount` can be larger than `fileCount`.
- `run.comparedPairs`: the number of pairs the run examined. In `node` mode nodes from the same file are not compared.
- `run.incomparablePairs`: how many of those pairs the comparer reported as incompatible.
- `run.repoCommit`, `run.blazeCommit`: the option values, or null when the options were not given.
- `failures`: one entry with `id` and `reason` per failed unit. A file that cannot be read gets `could not read file`. A Blaze failure gets `canonicalization failed: <exception type>`. A canonical text that the node serializer cannot split gets `serialization failed: <exception type>`. A fingerprint failure gets `fingerprinting failed: <error>`. The run continues after failures.
- `schemas`: `id` and `fingerprintLength` per fingerprinted unit. Ids are file ids in `whole` mode and `<file id>#<node id>` in `node` mode.
- `pairs`: `left`, `right`, `score`, sorted by score descending, then `left`, then `right` with ordinal comparison. Scores are rounded to 2 decimals. Ids are unit ids sorted with ordinal comparison.
- `schemaText`: the text for every unit id that appears in `pairs`. Whole mode embeds the raw file text, including when canonicalization ran. Node mode embeds the node string. The member is left out with `--no-embed-schemas`.

Timings are printed to stderr only. The report never contains timings.

## Limits

- Every pair is compared. For N units the number of comparisons is N(N-1)/2, so most comparisons involve unrelated units for real datasets. In `node` mode N is the number of nodes across all files, which is larger than the file count. There is no candidate generation or LSH index yet. The pipeline calls an `ICandidateSelector`; the current `AllPairsCandidateSelector` returns every pair, and a candidate generation step can replace it later without changing the pipeline.
- `--canonicalize on` runs one external process per file. The supported drafts are the defaults of `BlazeCanonicalizerOptions`; a schema with a missing or unsupported `$schema` becomes a `canonicalization failed` entry.
- `node` mode uses a C# port of `docs/research/blaze-canonicalization/serialize_nodes.py`, format version 1.0. The port is checked against the stored Python output for the 28 sample schemas. Nested named `$defs` and `definitions` are not extracted recursively, matching the documented limitation of the Python serializer.
- `schemaText` embeds the text of every paired unit, so reports grow with the number and size of paired units. Use `--no-embed-schemas` when that is not needed.

## Notes

- The CLI holds a small algorithm catalog of its own. It duplicates the `AlgorithmRegistry` in the Api project because the CLI references Core and Blaze only. The two should be unified later.
- The CLI references the Blaze wrapper project from PR #29. That project must be in the solution before this branch builds.
- `compact` is `compact-bbit-minhash-v1` from `docs/research/fingerprint-candidates/COMPACT_FINGERPRINT_SPEC.md` (PR #34). Registering it does not select it as the project's algorithm.
- The current MinHash fingerprinter maps bad JSON to the `EmptyInput` error, so files with bad JSON appear in `failures` with the reason `fingerprinting failed: EmptyInput`.
- MinHash is a worked example in this repository and the `fake` algorithm is a test double. Their scores are not research results about schema similarity.

## Example command

```
dotnet run --project src/JsonSchemaSimilarity.Cli -- --input docs/research/dataset/schemas --algorithm minhash --threshold 60 --output pairs.json
```

With Blaze and node granularity:

```
dotnet run --project src/JsonSchemaSimilarity.Cli -- --input <folder> --algorithm compact --canonicalize on --blaze-path <canonicalize binary> --granularity node --threshold 90 --output nodes.json
```
