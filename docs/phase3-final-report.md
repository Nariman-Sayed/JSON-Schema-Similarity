# Phase 3 final report

Date: 2026-12-10
Author: Nariman
Status: final draft for review.

This report covers the remaining Phase 3 tasks assigned to Nariman: open and
update pull requests, the compact fingerprint C# port, real-binary Blaze
integration, folder pipeline options, SchemaStore runs, the experiment log, the
review dashboard, and this report.

Tags used below: [V] verified from a file, line, or command output. [I]
inference. [U] unknown or not established.

## 1. Short version

- The compact fingerprint C# port is in PR #34. It reproduces the Python golden
  vectors on the supplied cases. Passing tests show the port works, not that the
  measure ranks schemas well. [V]
- Real-binary Blaze canonicalization is wired into the API (PR #29) and the
  folder pipeline (PR #28). The 28 dataset files canonicalize with no
  differences against the expected output. [V]
- The folder pipeline supports `--canonicalize on`, `--granularity node`,
  `--blaze-path` / `JSS_BLAZE_PATH`, and `--algorithm compact`. [V]
- The whole-schema SchemaStore run without canonicalization fingerprinted all
  1033 files, compared 533,028 pairs, and kept 1,053 compact pairs and 3,312
  MinHash pairs at threshold 80. [V]
- The whole-schema SchemaStore run with Blaze canonicalization fingerprinted 900
  of 1033 files with compact, compared 404,550 pairs, and kept 604 pairs at
  threshold 80. The matching MinHash run fingerprinted 879 files, but its
  scores collapse because its token extractor does not read Blaze's
  `allOf`/`definitions` output, so those MinHash counts are not usable as
  similarity evidence. [V] and [I]
- A 10-file sample exercises whole mode and node mode: 45 whole pairs, and
  169,551 node pairs from 676 node fingerprints. [V]
- The review dashboard loads real whole and node reports, filters rows, opens a
  pair, saves a decision, exports it, and raises no console errors (PR #35). [V]
- The experiment log records inputs, commands, results, and disagreements with
  the evaluation expectations. It does not claim the targets were
  preregistered. [V]

## 2. Status

The five work branches were rebased onto main `d6dcfe9` and force-pushed with
`--force-with-lease`; this report branch was created from the same main. A
GitHub API check (`fetch_mergeable.ps1`, and the same check repeated for PR #36)
printed `mergeable=True state=clean` for all six PRs. [V] The PR #28 head
`a6febfe` adds documentation over the tested commit `5ba51a4`:
`git diff --stat 5ba51a4 a6febfe -- src tests` prints nothing. [V]

| Task | Status | PR, branch, or commit | Evidence | Missing |
|---|---|---|---|---|
| MinHash comparison note rebase | Done | PR #27, `docs/minhash-csharp-vs-python-note`, `5ae9506` | Rebased onto `d6dcfe9`; test counts in section 3.1 [V] | None known |
| Compact fingerprint C# port | Done | PR #34, `feature/compact-fingerprint`, `e94bdb6` | Golden test file covers 23 schemas and 15 pairs [V]; test counts in section 3.1 | None known |
| Blaze real-binary API integration | Done | PR #29, `feature/blaze-dotnet-wrapper`, `96a5030` | `SAME=28 DIFF=0`, exit 0 [V]; test counts in section 3.1 | Binary is a Linux ELF and is not committed; rebuild per `docs/research/blaze-canonicalization/BLAZE_BUILD.md` |
| Folder pipeline options | Done | PR #28, `feature/folder-pipeline-cli`, tested at `5ba51a4` | Dataset whole and node reports [V]; test counts in section 3.1; later branch commits are documentation only | None known |
| SchemaStore whole, no canonicalization | Done | PR #28 branch | 1033 files, 533,028 pairs; compact kept 1,053, MinHash kept 3,312 [V] | None known |
| SchemaStore whole with Blaze | Done with limits | PR #28 branch | Compact: 900 fingerprinted of 1033, 404,550 pairs, 604 kept [V]. MinHash whole-on counts are not usable, see finding 4 | MinHash whole-on result |
| SchemaStore node sample | Done as a 10-file sample | PR #28 branch | 676 node fingerprints, 169,551 pairs, 4,826 kept [V] | Full 1033-file node run was not attempted |
| Experiment log | Done | PR #28 branch | `docs/research/phase3-pipeline/phase3-experiment-log.md` [V] | None known |
| Review dashboard | Done | PR #35, `feature/review-dashboard`, `929452c` | Browser check in `dashboard-929452c-browser.log` [V]; test counts in section 3.1 | Manual API-hosted check remains, see section 6 |
| Final report | This PR | PR #36, `docs/phase3-final-report` | This file and the logs in `docs/research/phase3-verification/` [V] | None known |

PRs owned by other members (#30 Menna, #25 and #14 Mohammed) were not edited.
PR #33 was already merged on 2026-12-08 and is not part of this work. [V]

## 3. Numbers and the commands that produced them

### 3.1 Test runs

Each command was run in `C:\Users\RTX\jss-test-wt`, checked out at the listed
commit, with:

    dotnet test tests/<project> -c Release --nologo

The logs were rewritten on 2026-12-10 with one clean UTF-8 capture per test
project. [V]

| Commit | Project | Result | Log |
|---|---|---|---|
| `d6dcfe9` (main) | Core | 69 passed, 0 failed, 3 skipped, 72 total | `main-d6dcfe9.log` |
| `d6dcfe9` (main) | Api | 105 passed, 0 failed, 0 skipped, 105 total | `main-d6dcfe9.log` |
| `5ae9506` | Core | 69 passed, 0 failed, 3 skipped, 72 total | `docs-5ae9506.log` |
| `5ae9506` | Api | 105 passed, 0 failed, 0 skipped, 105 total | `docs-5ae9506.log` |
| `e94bdb6` | Core | 146 passed, 0 failed, 3 skipped, 149 total | `compact-e94bdb6.log` |
| `e94bdb6` | Api | 107 passed, 0 failed, 0 skipped, 107 total | `compact-e94bdb6.log` |
| `96a5030` | Core | 69 passed, 0 failed, 3 skipped, 72 total | `blaze-96a5030.log` |
| `96a5030` | Blaze | 47 passed, 0 failed, 0 skipped, 47 total | `blaze-96a5030.log` |
| `96a5030` | Api | 112 passed, 0 failed, 0 skipped, 112 total | `blaze-96a5030.log` |
| `5ba51a4` | Core | 146 passed, 0 failed, 3 skipped, 149 total | `cli-5ba51a4.log` |
| `5ba51a4` | Blaze | 47 passed, 0 failed, 0 skipped, 47 total | `cli-5ba51a4.log` |
| `5ba51a4` | Cli | 28 passed, 0 failed, 0 skipped, 28 total | `cli-5ba51a4.log` |
| `5ba51a4` | Api | 114 passed, 0 failed, 0 skipped, 114 total | `cli-5ba51a4.log` |
| `929452c` | Core | 69 passed, 0 failed, 3 skipped, 72 total | `dashboard-929452c.log` |
| `929452c` | Api | 108 passed, 0 failed, 0 skipped, 108 total | `dashboard-929452c.log` |

Logs are in `docs/research/phase3-verification/`. All runs exited 0. [V]

The 3 skipped Core tests are the existing MinHash expectations in
`PendingAlgorithmExpectations`. They stay skipped because MinHash is a worked
example, not a selected algorithm. [V]

### 3.2 Blaze canonicalization of the dataset

Command: `bash docs/research/blaze-canonicalization/run_all.sh`, captured by
`capture_blaze_run_all.sh`.

Output: `docs/research/phase3-pipeline/blaze-run-all.log`, last lines
`SAME=28 DIFF=0` and `EXIT=0`. [V]

This checks that the built binary reproduces the expected canonical output for
the 28 dataset files. It does not check the fingerprint scores.

### 3.3 Folder pipeline on the controlled dataset

Commands: `docs/research/phase3-pipeline/dataset_reports.sh`.

| Run | Files | Fingerprinted | Failed | Compared pairs | Kept | Wall clock |
|---|---:|---:|---:|---:|---:|---:|
| compact, whole, threshold 0 | 15 | 14 | 1 | 91 | 91 | 932 ms |
| compact, node, Blaze, threshold 90 | 15 | 15 | 1 | 104 | 3 | 4129 ms |

Source: `dataset-compact-whole.stderr.txt` and
`dataset-compact-node.stderr.txt`, quoted exactly in the experiment log
section 5.2. The node `fingerprinted` count is the number of node fingerprints,
not files. [V]

The one failure is the tracked 0-byte file `ested-profile-b.json`: `EmptyInput`
in whole mode and `InvalidSchemaException` in node mode. [V]

Determinism: `check_determinism.sh` reran the whole report and compared it byte
for byte: `BYTE_IDENTICAL=yes`, exit 0. [V]

MinHash on the same input (`run_minhash_dataset.sh`, output
`dataset-minhash.json`) fingerprinted 14 files and compared 91 pairs. The command

    $r = Get-Content docs/research/phase3-pipeline/dataset-minhash.json -Raw | ConvertFrom-Json
    $r.pairs | Where-Object { ($_.left -eq 'address-inline.json' -and $_.right -eq 'person-age-removed.json') -or ($_.left -eq 'event.json' -and $_.right -eq 'person-a.json') } | Select-Object left, right, score

prints 10.16 for `address-inline.json` against `person-age-removed.json` and
5.47 for `event.json` against `person-a.json`. [V]

### 3.4 Compact C# against the Python golden vectors

The folder pipeline was compared with `golden_fingerprints.json` for the 11 CASE
pairs. All 11 agree within 0.005, which is the rounding of the 2-decimal report:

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

The comparison command, run from the repository root:

    $g = Get-Content docs/research/fingerprint-candidates/golden_fingerprints.json -Raw | ConvertFrom-Json
    $r = Get-Content docs/research/phase3-pipeline/dataset-compact-whole.json -Raw | ConvertFrom-Json
    foreach ($p in $g.pairs) {
      $l = $p.left_id -replace '^dataset/',''
      $rr = $p.right_id -replace '^dataset/',''
      $m = $r.pairs | Where-Object { ($_.left -eq $l -and $_.right -eq $rr) -or ($_.left -eq $rr -and $_.right -eq $l) }
      if ($m) { "{0} golden={1:F6} csharp={2:F2} diff={3:+0.0000;-0.0000;0.0000}" -f $p.id,$p.similarity_percent,([double]$m.score),(([double]$m.score)-$p.similarity_percent) }
    }

It printed the 11 CASE rows above and `MATCHED=11`. [V]

The 4 EXACT vectors are not in `dataset/schemas`, so the folder pipeline does
not exercise them. The unit test in `CompactGoldenVectorTests.cs` does. [V]

Every `fingerprintLength` in the dataset reports is 100, so the 100-character
rule is met on that run. [V]

### 3.5 Python reference benchmark

Command: `python docs/research/fingerprint-candidates/phase3_benchmark.py`.
Output: `phase3-benchmark-run.log`, 43 lines, exit 0.

Selected numbers:

| Measurement | Value | Source line |
|---|---:|---|
| bBit-MinHash b=4 MAE at L=100 | 0.0215 | experiment 1 table |
| MinHash-32bit MAE at L=100 | 0.0483 | experiment 1 table |
| SimHash MAE at L=100 | 0.2033 | experiment 1 table |
| Lowest Experiment 2 score | 10.30% (unrelated) | experiment 2 table |
| Highest Experiment 2 score | 100.00% (identical) | experiment 2 table |
| Tiny schema `min` 0 against 18, graded estimate | 86.26% | experiment 3 table |
| Dataset person `min` 0 against 18, graded estimate | 74.95% | experiment 3 table |

[V] The benchmark is one run on its own cases, not a general performance claim.
[I]

### 3.6 SchemaStore whole-schema runs without Blaze

Commands: `docs/research/phase3-pipeline/run_all_modes.sh`, with
`DOTNET_PROCESSOR_COUNT=2`.

| Algorithm | Files | Failed | Compared pairs | Kept at 80 | CLI wall clock | Runner wall clock |
|---|---:|---:|---:|---:|---:|---:|
| compact | 1033 | 0 | 533028 | 1053 | 936950 ms | 998 s |
| minhash | 1033 | 0 | 533028 | 3312 | 10973 ms | 13 s |

Source: `run.log`, `whole-off-compact.stderr.txt`, and
`whole-off-minhash.stderr.txt`. [V]

Score distribution above 80:

| Score band | Compact | MinHash |
|---|---:|---:|
| exactly 100 | 3 | 2767 |
| 95 to 99.99 | 529 | 103 |
| 90 to 94.99 | 212 | 88 |
| 85 to 89.99 | 117 | 165 |
| 80 to 84.99 | 192 | 189 |

Source:
`powershell -NoProfile -ExecutionPolicy Bypass -File docs/research/phase3-pipeline/summarize_report.ps1 -Path docs/research/phase3-pipeline/whole-off-<algorithm>.json`. [V]

An earlier whole-off compact run took 244162 ms and kept the same 1053 pairs
(`run-interrupted.log`). Timings differ with host load and CPU settings. [V]
for the numbers, [I] for the cause. Timings are not a performance claim.

### 3.7 SchemaStore whole-schema runs with Blaze

Commands: `docs/research/phase3-pipeline/run_whole_on.sh`, captured in
`run.log`. Both CLI processes exited 0. [V]

| Algorithm | Files | Fingerprinted | Failed | Compared pairs | Kept at 80 | CLI wall clock | Runner wall clock |
|---|---:|---:|---:|---:|---:|---:|---:|
| compact | 1033 | 900 | 133 | 404550 | 604 | 1539151 ms | 1666 s |
| minhash | 1033 | 879 | 154 | 385881 | 322216 | 1742495 ms | 1872 s |

Source: `run.log`, `whole-on-compact.json`, `whole-on-minhash.json.gz`, and
`summarize_report.ps1`. The MinHash report is committed gzipped; `gzip -d`
restores it. [V]

Every failure is a canonicalization failure. No file reached the
fingerprinting step and failed there. [V]

| Reason | Compact | MinHash |
|---|---:|---:|
| `BlazeFailedException` | 81 | 81 |
| `BlazeTimeoutException` | 33 | 54 |
| `UnsupportedDraftException` | 19 | 19 |
| total | 133 | 154 |

The same input produced 33 timeouts in the compact run and 54 in the MinHash
run. The cause of that difference is not established. [U] The report does not
record which draft each unsupported file declares, so no draft distribution is
claimed. [U]

Compact score distribution above 80:

| Score band | Compact |
|---|---:|
| exactly 100 | 11 |
| 95 to 99.99 | 331 |
| 90 to 94.99 | 152 |
| 85 to 89.99 | 87 |
| 80 to 84.99 | 23 |
| total kept | 604 |

Source: `summarize_report.ps1` on `whole-on-compact.json`. [V]

The MinHash whole-on run is not usable as a similarity result: 322,099 of
322,216 kept pairs score exactly 100. Finding 4 gives the code path. [V] for
the counts, [I] for the cause of the collapse.

### 3.8 SchemaStore 10-file sample

Command: `bash docs/research/phase3-pipeline/sample_embedded.sh`, output in
`sample_embedded.log`. [V]

| Run | Files | Fingerprinted | Failed | Compared pairs | Kept | Wall clock |
|---|---:|---:|---:|---:|---:|---:|
| whole, compact, threshold 80 | 10 | 10 | 0 | 45 | 2 | 4459 ms |
| node, compact, Blaze, threshold 90 | 10 | 676 nodes | 2 | 169551 | 4826 | 34393 ms |

The whole run kept two versioned pairs at scores 98.38 and 96.77. The command
`$r = Get-Content docs/research/phase3-pipeline/sample-whole-embedded.json -Raw | ConvertFrom-Json; $r.pairs | Select-Object left, right, score`
prints them. The node run kept 642 pairs at exactly 100, 4117 at 95 to 99.99,
and 67 at 90 to 94.99. [V]

The two node failures are `xunit-2.2.json` and `xunit-2.3.json`, both
`UnsupportedDraftException`. The 676 fingerprints are nodes from the 8 files
that canonicalized, not 676 files. [V]

### 3.9 Review dashboard check

Check: `docs/research/phase3-verification/dashboard-929452c-browser.log`. The
worktree was clean at `929452c`, and the page was served from
`src/JsonSchemaSimilarity.Api/wwwroot` by `python3 -m http.server` in WSL. [V]

| Check | Observed |
|---|---|
| Reports loaded | `compact / whole / canonicalize off` and `compact / node / canonicalize on` |
| Whole metadata | algorithm compact, granularity whole, canonicalize false, threshold 0, fileCount 15, fingerprintedCount 14, failedCount 1, comparedPairs 91 |
| Whole failure | `ested-profile-b.json: fingerprinting failed: EmptyInput` |
| Whole pair rows | 91 |
| Minimum score 90 | 4 rows |
| Id filter `person` | 76 of 91 rows |
| Pair view | title `person-a.json vs person-identical-copy.json`, score 100, both panes rendered |
| Decision and export | `Same` saved for reviewer `nariman-check` with note `rendered check`; `review-decisions.json` contained that decision |
| Node metadata | fileCount 15, fingerprintedCount 15, failedCount 1, comparedPairs 104, threshold 90 |
| Node failure | `ested-profile-b.json: canonicalization failed: InvalidSchemaException` |
| Node pair rows | 3, all at 100 |
| Console warnings and errors | none |

`browser.click` failed on every element with a Chromium
`DOM.getNodeForLocation` error, so the row and button handlers were invoked
through `HTMLElement.click()` in `browser.evaluate`. The handlers, DOM updates,
localStorage entry, and downloaded file were real. `browser.fill` and
`browser.select` worked normally. The log records this tool limitation. [V]

This check used the static page, not the API host. The API test project still
runs at `929452c` (section 3.1). A manual check against the API-hosted
`/dashboard/` remains in section 6. [I]

## 4. Findings

1. **The compact port matches the Python reference on the supplied cases.**
   All 11 CASE scores agree within report rounding (section 3.4), and the
   23-schema golden test passes (section 3.1). [V] This does not show the
   measure is good, only that it is faithfully ported. [I]

2. **A small constraint change does not score above 90% on small schemas.**
   The expectation says it should. Python and C# both give CASE-04 74.95%
   compact (section 3.4) and 87.50% MinHash, and the tiny 2-property case 86.26%
   (section 3.5). This is a disagreement with the expectation, not a porting
   bug. [V]

3. **CASE-03 and CASE-07 are low for the compact algorithm.** `$ref` against
   inline scores 11.92% and a property rename scores 36.16% (section 3.4), while
   the expectations call them equivalent or very similar. Reference resolution
   is not part of canonicalization, so the CASE-03 result is allowed by rule 2,
   but it is still far from high similarity. [V] and [I]

4. **MinHash returns too many exact 100 scores, and Blaze canonicalization
   makes it worse.** Without canonicalization, 2767 of 3312 kept SchemaStore
   pairs are exactly 100, against 3 for compact (section 3.6). On the small
   dataset the same MinHash implementation does not do this: unrelated pairs
   score 10.16 and 5.47 (section 3.3). With Blaze canonicalization, 322,099 of
   322,216 kept pairs are exactly 100 (section 3.7). [V]
   The code path is visible: `MinHashFingerprinter.ExtractTokens` adds tokens
   only from a top-level `properties` object and recurses only through
   `properties`, while Blaze moves the schema body into `allOf` and
   `definitions`. When the token set is empty the fingerprinter adds the single
   token `empty_schema`, so those schemas share one signature
   (`src/JsonSchemaSimilarity.Core/Algorithms/MinHashFingerprinter.cs`, lines
   46-49 and 91-127). The report stores fingerprint lengths, not signature
   values, and 804 of the 879 whole-on MinHash entries have the same length,
   1341 characters. The link between those entries and the empty-token path is
   an inference, not a stored value. [V] for the code and lengths, [I] for the
   link. The exact-100 volume without canonicalization remains unexplained.
   [U]

5. **One tracked dataset file is empty.** `ested-profile-b.json` is 0 bytes in
   commit `affafc8` (Moaid, 2026-10-30). The commands
   `Get-Item docs/research/dataset/schemas/ested-profile-b.json | Select-Object Length`
   and `git log --oneline --follow -- docs/research/dataset/schemas/ested-profile-b.json`
   show the size and the commit. It causes every dataset failure. It was
   reported, not deleted, because it is another member's file. [V]

6. **Blaze times out on some clinical schemas.** The whole-on runs hit 33
   compact timeouts and 54 MinHash timeouts (section 3.7). The pipeline
   therefore uses `DOTNET_PROCESSOR_COUNT=2` (`run_whole_on.sh`). [V] The cause
   of the compact/MinHash timeout difference is not established. [U]

7. **WSL crash dumps filled the Windows disk.** Two Blaze crashes produced two
   1027 MB dumps in `%LOCALAPPDATA%\Temp\wsl-crashes`, leaving the disk at 0
   bytes free. The sizes came from
   `Get-ChildItem "$env:LOCALAPPDATA\Temp\wsl-crashes" | Select-Object Name, Length`.
   Setting `maxCrashDumpCount=-1` in `%USERPROFILE%\.wslconfig` and restarting
   WSL disabled the dumps. This is a local machine setting, not part of the
   repository. [V]

8. **The whole-on compact counts are volume, not quality.** 604 pairs were kept
   at threshold 80 out of 404,550 compared pairs. SchemaStore has no labels in
   this repository, so the count does not measure precision or recall. [V] for
   the counts and the absence of labels, [I] for the consequence.

## 5. Compact specification and the Python reference

The compact specification is
`docs/research/fingerprint-candidates/COMPACT_FINGERPRINT_SPEC.md`. The Python
reference is `docs/research/fingerprint-candidates/phase3_benchmark.py`.

Checked agreements:

| Item | Specification | Python |
|---|---|---|
| Seed | 42 | `SEED = 42` (line 28) |
| Exact prefix bytes | 8 | `EXACT_BYTES = 8` (line 30) |
| Slot width | 4 bits, mask 0x0F | `& 0x0F` in packing and unpacking (lines 290, 302) |
| Slot count | K=132 | header prints `K=132` (line 958) |
| Fingerprint length | 100 | `MAX_CHARS = 100` (line 31) |
| Hash input | `42:<salt>:<token>`, little-endian first 8 bytes | `phase3_benchmark.py` lines 266-268 |

No disagreement was found in the constants, layout, estimator, or the supplied
golden vectors. The C# golden test passes against those vectors. [V] This is
not an exhaustive differential test on random schemas; that was not run. [U]

## 6. Manual steps for Nariman

1. **Merge order.** Merge PR #34 (compact) and PR #29 (Blaze) before PR #28
   (CLI), because the CLI branch includes both through merge commits. Merge
   PR #36 (this report) after PR #28 so the report's links to the experiment log
   and reports resolve. PR #35 (dashboard) and PR #27 (MinHash note) are
   independent. All six PRs are currently `mergeable=True state=clean`; heads are
   in section 2. Do not merge anything into main on my behalf. [V]
2. **Re-run the tests in the branches you plan to merge.** Commands:
   `dotnet test tests/JsonSchemaSimilarity.Core.Tests -c Release`,
   `dotnet test tests/JsonSchemaSimilarity.Api.Tests -c Release`,
   `dotnet test tests/JsonSchemaSimilarity.Blaze.Tests -c Release`,
   `dotnet test tests/JsonSchemaSimilarity.Cli.Tests -c Release`.
   Expected counts are in section 3.1.
3. **Decide about the 0-byte file.** If you want a clean dataset run, delete
   `docs/research/dataset/schemas/ested-profile-b.json` in a PR that Moaid can
   review. After copying the 14 non-empty files to a temporary folder and
   running the whole-schema pipeline, the result was: 14 files, 14 fingerprinted,
   0 failed, 91 pairs kept, 378 ms
   (`check_clean_dataset.sh`, stderr
   `processed 14 files, fingerprinted 14, failed 0; compared 91 pairs, kept 91, in 378 ms`). [V]
   The node run with the file removed is expected to keep 104 compared pairs and
   0 failures, because the empty file produced no nodes; that one is [I], not
   measured.
4. **The Blaze whole run is finished.** If you rerun it, use
   `bash docs/research/phase3-pipeline/run_whole_on.sh` in WSL when the machine
   is free, then read `run.log`. The script sets `ulimit -c 0` and
   `DOTNET_PROCESSOR_COUNT=2`. Expect several files to fail with
   `BlazeTimeoutException`, `BlazeFailedException`, or
   `UnsupportedDraftException`. Read the `failures` list in the report instead
   of assuming every file succeeded. [V]
5. **Rebuild Blaze if needed.** The binary is not committed. Follow
   `docs/research/blaze-canonicalization/BLAZE_BUILD.md` with the pinned commit
   `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`. The result is
   `third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize`.
6. **Check the dashboard by hand against the API.** Start the API, open
   `http://localhost:5080/dashboard/`, load
   `docs/research/phase3-pipeline/dataset-compact-whole.json` and
   `dataset-compact-node.json`, and confirm the labels and filters in section
   3.9. The static-page check is already recorded in
   `dashboard-929452c-browser.log`.
7. **Keep the local WSL crash dump setting.** `%USERPROFILE%\.wslconfig` has
   `maxCrashDumpCount=-1`. Without it, a Blaze crash can write a 1 GB dump and
   fill a small disk.

## 7. Open items and limits

- Whole-on MinHash is not usable as a similarity result because of the
  `empty_schema` collapse. A fix would require the token extractor to walk the
  whole canonical document, and it would change the MinHash scores. That was
  not done here. [V] and [I]
- The node experiment on SchemaStore is a 10-file sample, not the full 1033
  files. A full node run is quadratic in the number of nodes and was not
  attempted. [V] for the sample; [I] for the reason.
- The folder pipeline compares all pairs, so it is quadratic. There is no
  candidate generation. [V]
- SchemaStore pairs have no ground-truth labels. Counts above a threshold
  measure output volume, not precision or recall. [V] for the absence of
  labels, [I] for the consequence.
- Three MinHash tests remain skipped. [V]
- The 0-byte dataset file is still in the tree. [V]
- The Blaze binary is not committed and must be rebuilt. [V]
- Timings are wall clock on one machine and are not a performance claim. [V]
- The dashboard browser check used the static page, not the API host. [V]

## 8. Reproduction

The commands and scripts are in `docs/research/phase3-pipeline/`, described in
the experiment log section 11. The test logs for section 3.1 are in
`docs/research/phase3-verification/`.
