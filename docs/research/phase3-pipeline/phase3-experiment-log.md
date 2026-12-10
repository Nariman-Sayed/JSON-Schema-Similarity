# Phase 3 compact fingerprint: experiment log

This log records the Phase 3 compact-fingerprint work: what was run, the exact
commands, the results that the commands printed, and where the results disagree
with the evaluation expectations. Every number below comes from a command in
this file or from a committed report with the command that produced it.

Tags: [V] verified from a file, line, or command output. [I] inference. [U]
unknown or not established.

Run dates: 2026-12-08, 2026-12-09, and 2026-12-10.

## 1. Inputs and versions

### 1.1 Code and binary versions

| Item | Value | Evidence |
|---|---|---|
| Repository | Nariman-Sayed/JSON-Schema-Similarity | `git remote -v` |
| Compact C# port | commit `e94bdb6`, branch `feature/compact-fingerprint`, PR #34 | `git log -1 e94bdb6` |
| Folder pipeline | tested at commit `5ba51a4`, branch `feature/folder-pipeline-cli`, PR #28; later commits on the branch are documentation only | `git log -1 5ba51a4` |
| Blaze wrapper | commit `96a5030`, branch `feature/blaze-dotnet-wrapper`, PR #29 | `git log -1 96a5030` |
| Review dashboard | commit `929452c`, branch `feature/review-dashboard`, PR #35 | `git log -1 929452c` |
| Blaze source | commit `4ae44feca874fa8476f52fbbbb07dd787bf17d9f` | `git -C third_party/blaze rev-parse HEAD` [V] |
| Blaze binary | `third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize` | `file` reports ELF 64-bit [V] |

The pipeline runs below were made from commit `8489757`, the pre-rebase commit
of the folder pipeline branch. The branch was later rebased onto main `d6dcfe9`
and its head is now `5ba51a4`. `git diff --stat 8489757 745a76a -- src tests`
and `git diff --stat 745a76a 5ba51a4 -- src tests` both print nothing, so the
code is unchanged across the rebase and the report commits; the later commits add
documentation and reports. [V] The reports keep the run-time
`repoCommit` value `8489757f093b0b9feea40736c534e353152dc3b5`.

The Blaze source commit date is 2026-11-27 (`git -C third_party/blaze log -1
--date=short`). The binary was built from that commit inside WSL Ubuntu 22.04.

### 1.2 Data

| Item | Value | Evidence |
|---|---|---|
| SchemaStore fork clone | commit `53521afb84d347132bc1daffcf5d1dfba5f6957b` | `git rev-parse HEAD` in `/home/nariman/schemastore` [V] |
| SchemaStore input folder | `src/schemas/json` | path in every run command |
| SchemaStore file count | 1033 | report field `fileCount` [V] |
| Controlled dataset | `docs/research/dataset/schemas` | 15 tracked JSON files [V] |
| Controlled dataset empty file | `ested-profile-b.json`, 0 bytes | `Get-ChildItem ... | Where-Object Length -eq 0` [V] |
| Python golden vectors | `docs/research/fingerprint-candidates/golden_fingerprints.json`, 15 pairs (11 CASE, 4 EXACT) | `ConvertFrom-Json` count [V] |
| Python reference script | `docs/research/fingerprint-candidates/phase3_benchmark.py` | command below [V] |

The file `ested-profile-b.json` is a tracked 0-byte file added in commit
`affafc8` (Moaid, 2026-10-30). It looks like a truncated copy of
`nested-profile-b.json`. It was not deleted because it is another member's file.
It causes the single failure reported in the dataset runs below. [V] for the
bytes and commit. [I] for the truncated-name explanation.

## 2. Expectations used for the comparison

File:
`docs/research/similarity-investigation/phase3-evaluation-expectations.md`.

The file changed twice. Commit `f399deb` (Moaid Hashem, 2026-11-27) is the
version that existed when this work started. Commit `90bc62e` (Moaid Hashem,
2026-12-09), on current main, rewrote it. The current version says the numerical
targets are evaluation targets and "must not be described as having been
preregistered before those earlier runs." This log therefore records the rules
and the results and does not claim the targets were preregistered. [V] for the
commit dates, authors, and quoted sentence.

The rules below are quoted from the current main version (`d6dcfe9`):

1. **Compact fingerprint length:** every serialized fingerprint in the
   compact-format experiment must be no longer than 100 characters.
2. **Exact-match rule:** a score of 100% is reserved for exact equality of the
   representation being compared. If an approach uses documented
   canonicalization, equality means that the canonical outputs are exactly
   equal. A `$ref` schema and an inline schema may receive 100% only when the
   documented canonicalization explicitly resolves the reference and produces
   exactly equal canonical outputs.
3. **Small constraint change:** the controlled `minimum: 0` against
   `minimum: 18` pair should score above 90% and below 100%.

The current file also defines precision, recall, and F1 targets of at least 90%
on held-out labelled pairs and a leave-one-out protocol. Those classification
targets were not computed here; the labelled set has 11 pairs and this work did
not run a held-out classifier. That part is [U] for this report.

The CASE expectations are in section 2 of that file. They are quoted in the
comparison table in section 5.3.

## 3. Experiment A: Python reference benchmark

Command, from the repository root in WSL:

    python docs/research/fingerprint-candidates/phase3_benchmark.py

Output: `docs/research/fingerprint-candidates/phase3-benchmark-run.log`,
43 lines, exit 0. The header lists the algorithm as
`compact-bbit-minhash-v1 (SHA-256 + 4-bit MinHash, K=132)`, repo commit
`8489757`, Blaze commit `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`, seed 42. [V]

### 3.1 Experiment 1: length against exact Jaccard

Observed mean absolute error at fingerprint length 100 (full table in the log):

| Algorithm | MAE at L=100 |
|---|---:|
| MinHash-32bit | 0.0483 |
| bBit-MinHash (b=1) | 0.0245 |
| bBit-MinHash (b=2) | 0.0291 |
| bBit-MinHash (b=4) | 0.0215 |
| bBit-MinHash (b=8) | 0.0315 |
| OPH-bBit (b=4) | 0.0764 |
| SimHash | 0.2033 |

In this run bBit-MinHash with b=4 has the lowest MAE at L=100 among the listed
variants. [V] This is one run on one set of cases. It is not a claim that b=4 is
the best choice in general. [I]

### 3.2 Experiment 2: whole-schema against per-node canonical forms

Lowest and selected observed scores (whole / per-node):

| Pair | Whole | Per-node |
|---|---:|---:|
| identical after canonicalization | 100.00% | 100.00% |
| property renamed | 45.86% | 79.60% |
| small constraint change | 94.34% | 94.34% |
| property added | 82.22% | 93.54% |
| property removed | 49.90% | 76.70% |
| `$ref` against inline | 63.64% | 87.27% |
| integer against number | 69.29% | 79.53% |
| unrelated | 10.30% | 23.54% |

Scores range from 10.30% to 100.00%, so this run does not show the earlier
all-100 failure that the Experiment 2 guard was added for. [V]

### 3.3 Experiment 3: constraint sensitivity

Rule 3 in the current expectations file says a small constraint change should
score above 90%. The run passes for larger schemas and fails for small ones:

| Case | Plain estimate | Graded estimate | Above 90%? |
|---|---:|---:|---|
| Tiny 2-property, `min` 0 against 18 | 84.65% | 86.26% | no |
| Dataset person, no `min` against 18 | 83.03% | 74.95% | no |
| 5-property user, `min` 0 against 18 | 95.96% | 98.38% | yes |
| 10-property user, `min` 0 against 18 | 96.77% | 97.58% | yes |
| 10-property user, `max` 130 against 120 | 97.58% | 99.19% | yes |
| 10-property user, `maxLength` 50 against 100 | 97.58% | 98.38% | yes |
| Nested profile, `maxLength` 40 against 80 | 88.69% | 89.49% | no |
| 10-property user, `enum` 3 against 4 values | 99.90% | 99.90% | yes |

This is a real disagreement with rule 3 for small schemas. It is not a bug in
the port; the Python reference shows the same behaviour. [V]

## 4. Experiment B: C# compact port against the Python golden vectors

### 4.1 Unit tests

Command:

    dotnet test tests/JsonSchemaSimilarity.Core.Tests -c Release

At commit `e94bdb6`: 146 passed, 3 skipped, 149 total in Core; 107 passed in
Api. The same counts were observed at the pre-rebase commit `a4d5ef9`. The 3
skipped tests are the existing MinHash expectations in
`PendingAlgorithmExpectations`; they were not unskipped. [V]

The golden test file is
`tests/JsonSchemaSimilarity.Core.Tests/CompactGoldenVectorTests.cs`. It covers
23 schemas and 15 pairs (the 11 CASE pairs plus 4 EXACT pairs). [V]

Passing tests show that the C# code reproduces the recorded Python values on
these vectors. They do not show that the fingerprint is a good measure of
schema similarity. [I]

### 4.2 C# folder pipeline against the same golden values

The folder pipeline was run on `docs/research/dataset/schemas` and its 11 CASE
scores were compared with `golden_fingerprints.json`. The report stores scores
rounded to 2 decimal places, so a difference up to 0.005 is rounding. [V]

| Case | Golden | Compact C# | Difference |
|---|---:|---:|---:|
| CASE-01 | 100.000000 | 100.00 | 0.0000 |
| CASE-02 | 100.000000 | 100.00 | 0.0000 |
| CASE-03 | 11.919192 | 11.92 | +0.0008 |
| CASE-04 | 74.949495 | 74.95 | +0.0005 |
| CASE-05 | 72.525253 | 72.53 | +0.0047 |
| CASE-06 | 64.444444 | 64.44 | -0.0044 |
| CASE-07 | 36.161616 | 36.16 | -0.0016 |
| CASE-08 | 78.181818 | 78.18 | -0.0018 |
| CASE-09 | 9.494949 | 9.49 | -0.0049 |
| CASE-10 | 92.727273 | 92.73 | +0.0027 |
| CASE-11 | 6.262626 | 6.26 | -0.0026 |

All 11 values agree within rounding. [V] The 4 EXACT vectors are not in
`dataset/schemas`, so the folder run does not exercise them; the unit test does.
[V]

Comparison command:

    $g = Get-Content docs/research/fingerprint-candidates/golden_fingerprints.json -Raw | ConvertFrom-Json
    $r = Get-Content docs/research/phase3-pipeline/dataset-compact-whole.json -Raw | ConvertFrom-Json
    foreach ($p in $g.pairs) {
      $l = $p.left_id -replace '^dataset/',''
      $rr = $p.right_id -replace '^dataset/',''
      $m = $r.pairs | Where-Object { ($_.left -eq $l -and $_.right -eq $rr) -or ($_.left -eq $rr -and $_.right -eq $l) }
      if ($m) { "{0} golden={1:F6} csharp={2:F2} diff={3:+0.0000;-0.0000;0.0000}" -f $p.id,$p.similarity_percent,([double]$m.score),(([double]$m.score)-$p.similarity_percent) }
    }

It printed the 11 CASE rows above and `MATCHED=11`. The 4 EXACT ids are not in
the report, so they are not matched. [V]

Command that produced the compact column (`dataset_reports.sh`):

    dotnet JsonSchemaSimilarity.Cli.dll \
      --input docs/research/dataset/schemas \
      --algorithm compact --threshold 0 \
      --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
      --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
      --output dataset-compact-whole.json

Output: `dataset-compact-whole.json` and `dataset-compact-whole.stderr.txt`.

## 5. Experiment C: folder pipeline on the controlled dataset

### 5.1 Commands

Whole schema, no canonicalization:

    dotnet JsonSchemaSimilarity.Cli.dll \
      --input docs/research/dataset/schemas \
      --algorithm compact --threshold 0 \
      --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
      --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
      --output dataset-compact-whole.json

Node granularity with Blaze:

    dotnet JsonSchemaSimilarity.Cli.dll \
      --input docs/research/dataset/schemas \
      --algorithm compact --canonicalize on \
      --blaze-path third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize \
      --granularity node --threshold 90 \
      --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
      --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
      --output dataset-compact-node.json

The runner is `dataset_reports.sh`. Both runs exited 0. [V]

### 5.2 Observed report fields

| Field | Whole | Node |
|---|---:|---:|
| fileCount | 15 | 15 |
| fingerprintedCount | 14 | 15 |
| failedCount | 1 | 1 |
| comparedPairs | 91 | 104 |
| pairs kept at threshold | 91 (threshold 0) | 3 (threshold 90) |
| wall clock from stderr | 932 ms | 4129 ms |

Stderr lines, quoted exactly: [V]

    processed 15 files, fingerprinted 14, failed 1; compared 91 pairs, kept 91, in 932 ms
    processed 15 files, fingerprinted 15, failed 1; compared 104 pairs, kept 3, in 4129 ms

The one failure in both runs is `ested-profile-b.json`:

- whole: `fingerprinting failed: EmptyInput`
- node: `canonicalization failed: InvalidSchemaException`

Both follow from the file being 0 bytes. [V]

The 3 node pairs kept at threshold 90 are the three identical `person` root
nodes: `person-a.json#0`, `person-identical-copy.json#0`, and
`person-property-order.json#0`, all at 100. [V]

Determinism check: the whole run was repeated and compared byte for byte:

    bash docs/research/phase3-pipeline/check_determinism.sh

result `BYTE_IDENTICAL=yes`, exit 0. [V]

### 5.3 Observed scores against the CASE expectations

Compact column from `dataset-compact-whole.json`. MinHash column from a separate
dataset run of the existing C# MinHash algorithm (command in section 5.4).

| Case | Expected relationship and behaviour | Compact | MinHash | Agrees with expectation? |
|---|---|---:|---:|---|
| CASE-01 | Identical, 100% | 100.00 | 100.00 | yes |
| CASE-02 | Equivalent, 100% after order normalization | 100.00 | 100.00 | yes |
| CASE-03 | Equivalent, high similarity; 100% only with ref resolution | 11.92 | 32.81 | no, not high |
| CASE-04 | Very similar, above 90% and below 100% | 74.95 | 87.50 | no, below 90% |
| CASE-05 | Similar, high but below identical | 72.53 | 78.13 | below identical; no numeric bar was set |
| CASE-06 | Similar, high but below identical | 64.44 | 60.16 | below identical; no numeric bar was set |
| CASE-07 | Very similar, high but below identical | 36.16 | 57.03 | compact is low for "very similar" |
| CASE-08 | Very similar, high but below identical | 78.18 | 77.34 | below identical; no numeric bar was set |
| CASE-09 | Unrelated, low | 9.49 | 10.16 | yes |
| CASE-10 | Very similar, high but below identical | 92.73 | 85.94 | compact high; MinHash borderline |
| CASE-11 | Unrelated, low | 6.26 | 5.47 | yes |

Rule-level result:

| Rule | Result |
|---|---|
| 1. Identical scores 100 | met: CASE-01 is 100 |
| 2. Canonical equality | CASE-02 is 100; CASE-03 is 11.92 because reference resolution is not performed, which the rule allows |
| 3. Small constraint change above 90 | not met: CASE-04 is 74.95 (compact) and 87.50 (MinHash) |
| 4. Fingerprint at most 100 characters | met: every `fingerprintLength` in the dataset reports is 100 |
| 5. Add/remove/rename below identical | met: CASE-05, CASE-06, CASE-07 are all below 100 |
| 6. Unrelated below related | met: CASE-09 and CASE-11 are 9.49 and 6.26 |

Tags: the scores and the 100-character lengths are [V]. The rule verdicts are
[I] readings of the current expectation text against those scores.

### 5.4 MinHash comparison on the same dataset

Command:

    dotnet JsonSchemaSimilarity.Cli.dll \
      --input docs/research/dataset/schemas \
      --algorithm minhash --threshold 0 \
      --output dataset-minhash.json

Output: `dataset-minhash.json`, stderr
`processed 15 files, fingerprinted 14, failed 1; compared 91 pairs, kept 91, in 803 ms`.
The same 0-byte file fails. [V]

## 6. Experiment D: SchemaStore, whole schema, no canonicalization

Runner: `run_all_modes.sh`. Every run used `DOTNET_PROCESSOR_COUNT=2`, Windows
host, WSL Ubuntu 22.04. Times are wall clock on this machine and are not a
performance claim. [V]

### 6.1 Commands and results

Compact:

    dotnet JsonSchemaSimilarity.Cli.dll \
      --algorithm compact --threshold 80 \
      --input /home/nariman/schemastore/src/schemas/json \
      --no-embed-schemas \
      --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
      --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
      --output whole-off-compact.json

    processed 1033 files, fingerprinted 1033, failed 0; compared 533028 pairs, kept 1053, in 936950 ms

MinHash:

    dotnet JsonSchemaSimilarity.Cli.dll \
      --algorithm minhash --threshold 80 \
      --input /home/nariman/schemastore/src/schemas/json \
      --no-embed-schemas \
      --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
      --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
      --output whole-off-minhash.json

    processed 1033 files, fingerprinted 1033, failed 0; compared 533028 pairs, kept 3312, in 10973 ms

Reports: `whole-off-compact.json`, `whole-off-minhash.json`, plus the matching
`.stderr.txt` files. [V]

An earlier compact run of the same command took 244,162 ms and also kept 1053
pairs (`run-interrupted.log`, line 4). The clean rerun took 936,950 ms. The
output pair count is the same; the time differs with host load and CPU
settings. [V] for both times and counts. [I] for the timing explanation.

### 6.2 Score distribution above threshold 80

| Score band | Compact | MinHash |
|---|---:|---:|
| exactly 100 | 3 | 2767 |
| 95 to 99.99 | 529 | 103 |
| 90 to 94.99 | 212 | 88 |
| 85 to 89.99 | 117 | 165 |
| 80 to 84.99 | 192 | 189 |
| total kept | 1053 | 3312 |

All counts are from the two committed reports. [V]

MinHash gives exactly 100 to 2767 of its 3312 kept pairs, against 3 for compact.
This is not a blanket failure on small schemas: on the controlled dataset the
same MinHash implementation gives 10.16 to CASE-09 and 5.47 to CASE-11. [V] The
SchemaStore input contains many versioned schema families that are nearly
identical, which would explain many high scores. [I] The exact cause of the
exact-100 count is not established. [U]

### 6.3 Highest compact pairs

| Left | Right | Score |
|---|---|---:|
| databricks-asset-bundles.json | declarative-automation-bundles.json | 100 |
| sarif-2.1.0-rtm.5.json | sarif.json | 100 |
| sarif-external-property-file-2.1.0-rtm.5.json | sarif-external-property-file.json | 100 |
| abc-clinical-demand-forecast-3.0.0.json | abc-clinical-demand-forecast-4.0.0.json | 99.90 |
| abc-clinical-demand-forecast-5.3.0.json | abc-clinical-demand-forecast-6.0.0.json | 99.90 |

[V]

## 7. Experiment E: SchemaStore, whole schema, Blaze canonicalization

Status: completed on 2026-12-10. Runner: `run_whole_on.sh`. The runner records
the command, the exit code, and the CLI stderr in `run.log`.

Compact:

    dotnet JsonSchemaSimilarity.Cli.dll \
      --algorithm compact --canonicalize on \
      --blaze-path third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize \
      --threshold 80 \
      --input /home/nariman/schemastore/src/schemas/json \
      --no-embed-schemas \
      --repo-commit 8489757f093b0b9feea40736c534e353152dc3b5 \
      --blaze-commit 4ae44feca874fa8476f52fbbbb07dd787bf17d9f \
      --output whole-on-compact.json

MinHash: the same command with `--algorithm minhash` and
`--output whole-on-minhash.json`.

### 7.1 Report fields

| Field | Compact | MinHash |
|---|---:|---:|
| fileCount | 1033 | 1033 |
| fingerprintedCount | 900 | 879 |
| failedCount | 133 | 154 |
| comparedPairs | 404550 | 385881 |
| kept at threshold 80 | 604 | 322216 |
| CLI wall clock from stderr | 1,539,151 ms | 1,742,495 ms |
| runner wall clock from `run.log` | 1666 s | 1872 s |

Source: `run.log`, `whole-on-compact.json`, `whole-on-minhash.json.gz`, and
`summarize_report.ps1`. The MinHash report is committed gzipped because the
plain JSON is 35,356,701 bytes; `gzip -d` restores it. Both CLI processes exited
0; `failedCount` is a report field, not the process exit code. [V]

Every failure is a canonicalization failure. No file reached the fingerprinting
step and failed there. [V]

| Reason | Compact | MinHash | First id in the report |
|---|---:|---:|---|
| `BlazeFailedException` | 81 | 81 | `bitrise-step.json` |
| `BlazeTimeoutException` | 33 | 54 | `abc-clinical-demand-forecast-4.0.0.json` (compact), `airlock-microgateway-3.0.json` (MinHash) |
| `UnsupportedDraftException` | 19 | 19 | `block.json` |
| total | 133 | 154 | |

The same input produced 33 timeouts in the compact run and 54 in the MinHash
run. The cause of that difference is not established. [U]

The JSON report does not record which draft each unsupported file declares, so
this log does not claim a draft distribution. [U]

### 7.2 Score distribution above threshold 80

| Score band | Compact | MinHash |
|---|---:|---:|
| exactly 100 | 11 | 322099 |
| 95 to 99.99 | 331 | 0 |
| 90 to 94.99 | 152 | 0 |
| 85 to 89.99 | 87 | 36 |
| 80 to 84.99 | 23 | 81 |
| total kept | 604 | 322216 |

Source: `powershell -NoProfile -ExecutionPolicy Bypass -File
docs/research/phase3-pipeline/summarize_report.ps1 -Path
docs/research/phase3-pipeline/whole-on-<algorithm>.json`. [V]

### 7.3 The whole-on MinHash counts are not a similarity result

MinHash reports 322,099 pairs at exactly 100 out of 322,216 kept pairs. That is
almost every pair among the 879 fingerprinted files. The report also shows 804
of the 879 schema entries with the same fingerprint length, 1341 characters.
[V]

The cause is visible in the code and in one canonical output:

- Blaze moves the schema body into `allOf` and `definitions`. The first bytes of
  the canonical output for `abc-clinical-demand-forecast-1.0.0.json` are
  `"$schema"`, then `"allOf"`, then `"definitions"`, with no top-level
  `"properties"` (`inspect_canonical.sh`). [V]
- `MinHashFingerprinter.ExtractTokens` only adds tokens from a top-level
  `properties` object and only recurses through `properties`; it does not walk
  `allOf` or `definitions`
  (`src/JsonSchemaSimilarity.Core/Algorithms/MinHashFingerprinter.cs`,
  lines 91-127). [V]
- When the token set is empty, the fingerprinter adds the single token
  `empty_schema` (same file, lines 46-49), so every such schema gets the same
  signature and every pair scores 100. [V] for the code path. [I] that this is
  what happened for the 804 same-length entries; the report stores lengths, not
  the signature values.

The compact algorithm parses the whole canonical JSON, so it does not collapse
the same way. The whole-on compact counts in section 7.2 are the usable
whole-on result; the whole-on MinHash kept and exact-100 counts are not. [I]

This also means whole-on and whole-off MinHash counts cannot be compared. [I]

## 8. Experiment F: 10-file sample with embedded schema text

Runner:

    bash docs/research/phase3-pipeline/sample_embedded.sh

The script copies the 10 ids in `sample-ids.txt` from the SchemaStore clone to
`/home/nariman/ss-sample`, then runs whole and node mode. The whole run uses the
default embedded schema text. The node run uses `--canonicalize on`,
`--granularity node`, and threshold 90. [V]

| Run | Files | Fingerprinted | Failed | Compared pairs | Kept | Wall clock |
|---|---:|---:|---:|---:|---:|---:|
| whole, compact, threshold 80 | 10 | 10 | 0 | 45 | 2 | 4459 ms |
| node, compact, Blaze, threshold 90 | 10 | 676 nodes | 2 | 169551 | 4826 | 34393 ms |

Source: `sample_embedded.log`, `sample-whole-embedded.json`, and
`sample-node-embedded.json`. The script also prints runner wall clocks of 13 s
and 38 s. The script was rerun on 2026-12-10; the earlier run printed 4702 ms
and 59567 ms. The reports store no timing field, and the timestamped log above
is the committed evidence. [V]

The two whole pairs kept at 80 are versioned pairs:

| Left | Right | Score |
|---|---|---:|
| `abc-clinical-demand-forecast-1.0.0.json` | `abc-clinical-demand-forecast-2.0.0.json` | 98.38 |
| `abc-inventory-module-data-1.0.0.json` | `abc-inventory-module-data-2.0.0.json` | 96.77 |

[V]

The node run reports 2 failures, `xunit-2.2.json` and `xunit-2.3.json`, both
`UnsupportedDraftException`. The 676 fingerprints are nodes from the 8 files
that canonicalized, not 676 files. [V]

Node score distribution at threshold 90: 642 pairs at exactly 100, 4117 at 95
to 99.99, and 67 at 90 to 94.99. No specific score expectation was written for
this sample before the run, so no pass or fail verdict is claimed. [V] for the
counts; [U] for whether the ranking is correct, because the sample has no
labels.

## 9. Unexpected findings

1. **Tracked 0-byte dataset file.** `ested-profile-b.json` is a 0-byte tracked
   file from commit `affafc8`. It produces the only dataset failure in every
   run. It was reported, not deleted. [V]
2. **Constraint change below 90% on small schemas.** The Python reference and
   the C# port both score `minimum: 0` against `minimum: 18` below 90% when the
   schema is small (CASE-04: 74.95 compact, 87.50 MinHash). This disagrees with
   rule 3. [V]
3. **MinHash exact-100 volume without canonicalization.** 2767 of 3312 MinHash
   pairs at threshold 80 are exactly 100, against 3 for compact. Small unrelated
   dataset pairs are not affected. The cause on the large input is not
   established. [V] and [U]
4. **CASE-03 and CASE-07 are low for compact.** `$ref` against inline scores
   11.92 and a property rename scores 36.16, while the expectations describe
   them as equivalent or very similar. Reference resolution is not part of
   canonicalization, so the low CASE-03 score is allowed by rule 2, but it is
   still far from "high similarity". [V] and [I]
5. **Node mode needs canonicalization.** The CLI rejects
   `--granularity node` without `--canonicalize on`, so node comparisons are
   only available with the Blaze binary. Node pairs from the same file are
   skipped. [V]
6. **Rounding.** Reports store scores with 2 decimal places. Golden comparisons
   therefore have a tolerance of 0.005. [V]
7. **Whole-schema Blaze canonicalization failed on 133 of 1033 files.** The
   reasons were 81 `BlazeFailedException`, 33 `BlazeTimeoutException`, and 19
   `UnsupportedDraftException` in the compact run. The MinHash run had the same
   failures except 54 timeouts instead of 33. [V]
8. **MinHash collapses canonical schemas to one signature.** Whole-on MinHash
   scored 322,099 of 322,216 kept pairs at exactly 100 because its token
   extractor does not descend into Blaze's `allOf`/`definitions` output. The
   empty token set becomes the single token `empty_schema`. This makes the
   whole-on MinHash counts unusable as similarity evidence. [V] for the code and
   canonical output; [I] for the link to the 804 same-length entries.

## 10. Limits

- Passing tests and matching goldens show that the port reproduces the reference
  values. They do not show that the fingerprint ranks schemas well. [I]
- SchemaStore has no ground-truth labels for all pairs. Pair counts above the
  threshold measure output volume, not precision or recall. [V] for the absence
  of labels, [I] for the consequence.
- All pairs are compared, so cost grows as N(N-1)/2. There is no candidate
  generation in the folder pipeline. [V]
- The node experiment on SchemaStore is a 10-file sample, not the full 1033
  files. The sample produced 676 node fingerprints from 8 files, 169,551 node
  pairs, and 4,826 pairs kept at threshold 90 in 34,393 ms. Two files,
  `xunit-2.2.json` and `xunit-2.3.json`, failed with
  `UnsupportedDraftException`. A full node run is quadratic in the number of
  nodes and was not attempted. [V] for the sample numbers and failures; [I] for
  the reason not to extend it.
- The whole-schema Blaze run fingerprinted 900 of 1033 files with compact. The
  MinHash whole-schema Blaze run cannot be used for comparison because of the
  empty-token collapse in section 7.3. [V]
- The node sample uses embedded schema text (`--embed-schemas` default). It does
  not test the `--no-embed-schemas` path with node mode. [V]

## 11. Reproduction

Scripts and reports live in `docs/research/phase3-pipeline/`:

| File | Purpose |
|---|---|
| `run_all_modes.sh` | whole-schema compact and MinHash on SchemaStore without Blaze |
| `run_whole_on.sh` | whole-schema compact and MinHash with Blaze |
| `dataset_reports.sh` | controlled dataset whole and node runs |
| `dataset_reports.log` | exit codes and stderr for the dataset runs |
| `check_determinism.sh` | byte-for-byte rerun of the dataset whole report |
| `run_minhash_dataset.sh`, `copy_minhash_report.sh` | dataset MinHash comparison |
| `blaze-run-all.log`, `capture_blaze_run_all.sh` | Blaze canonicalization of the 28 dataset files, `SAME=28 DIFF=0`, exit 0 |
| `sample_embedded.sh`, `sample-ids.txt` | 10-file whole and node sample with embedded schema text |
| `sample_embedded.log` | 2026-12-10 sample rerun: commands, exit codes, and stderr |
| `sample-whole-embedded.json`, `sample-node-embedded.json` | sample reports: 10 files, 45 whole pairs, 676 node fingerprints, 169,551 node pairs |
| `summarize_report.ps1` | counts, failure reasons, and score bands from one report JSON |
| `inspect_canonical.sh` | prints the first bytes of one Blaze canonical output |
| `check_clean_dataset.sh` | whole run with the 0-byte dataset file removed |
| `fetch_mergeable.ps1` | GitHub API mergeable state and head SHA for the five PRs |
| `fetch_pr_activity.ps1` | GitHub API comments and reviews for the five PRs |
| `run.log`, `run-interrupted.log` | all pipeline runs, including the interrupted attempts |
| `whole-on-minhash.json.gz` | MinHash whole-on report, gzipped (2,017,292 bytes from 35,356,701) |
