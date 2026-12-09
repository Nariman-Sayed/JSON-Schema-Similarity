# Review dashboard

The API serves a static review dashboard at `/dashboard/`. It is plain HTML,
CSS, and JavaScript with no framework, no build step, and no external
dependencies. The existing static files setup (`UseDefaultFiles` and
`UseStaticFiles` in `Program.cs`) serves it from
`src/JsonSchemaSimilarity.Api/wwwroot/dashboard/`.

The dashboard reads report files produced by a separate command line tool and
lets a reviewer record decisions about pairs. It is a review tool, not a
benchmark.

## How to open it

1. Start the API, for example with `dotnet run --project src/JsonSchemaSimilarity.Api`.
   The `http` launch profile listens on http://localhost:5080.
2. Open http://localhost:5080/dashboard/ in a browser.

## The report format

A report is a JSON object with `formatVersion` `1`, as written by the folder
pipeline in `docs/pipeline.md`: 

```json
{
  "formatVersion": 1,
  "run": {
    "algorithm": "...",
    "granularity": "whole",
    "canonicalize": true,
    "threshold": 80,
    "inputFolder": "...",
    "fileCount": 0,
    "fingerprintedCount": 0,
    "failedCount": 0,
    "comparedPairs": 0,
    "incomparablePairs": 0,
    "repoCommit": "...",
    "blazeCommit": "..."
  },
  "failures": [ { "id": "...", "reason": "..." } ],
  "schemas": [ { "id": "...", "fingerprintLength": 0 } ],
  "pairs": [ { "left": "...", "right": "...", "score": 0.0 } ],
  "schemaText": { "<id>": "<raw schema text>" }
}
```

Scores are percentages from 0 to 100, the same scale the pipeline uses for
`--threshold`. `run.threshold` is also 0 to 100. The pipeline output files in
`docs/research/phase3-pipeline/` use this scale.

- `run` holds the metadata of one tool run and is shown as it appears in the
  file.
- `failures` lists files that could not be fingerprinted, with a reason.
- `pairs` lists compared pairs in the order given by the tool. The dashboard
  does not reorder them.
- `schemaText` maps schema ids to raw text. It may be partial. When a pair is
  opened and the text for one id is missing, that pane shows a message instead
  of schema text.
- A top level `note` field, when present, is shown to the reader. The synthetic
  test fixture uses it to say that its scores are made up for UI testing.

Files with any other `formatVersion` value are rejected with a message.

## Loading the Phase 3 pipeline output

The Phase 3 pipeline (PR #28) writes one report per mode to
`docs/research/phase3-pipeline/`. Open the dashboard, choose "Report files",
and select one or more of those files. The selector shows the algorithm, the
granularity, and whether canonicalization ran, so reports from different modes
are distinguishable. Reports produced with `--no-embed-schemas` have no
`schemaText`, so the pair panes show a message instead of schema text.

## Using the dashboard

- Load one or more report files with the file input. The selector lists the
  loaded reports as "algorithm / granularity / canonicalize on|off". Selecting
  one shows its run metadata, its failures list, and its pairs.
- The pairs table lists the pairs in report order. The minimum score control
  (0 to 100) and the id filter narrow the rows; the id filter matches
  substrings of either id, case-insensitively. Clicking a row, or focusing it
  and pressing Enter, opens the pair.
- The pair view shows the two schemas side by side from `schemaText`, in two
  read only panes. A line is marked when its trimmed content does not appear
  anywhere in the other schema's text. When the other schema has no text,
  nothing is marked.

## Review decisions

- Enter a reviewer name, then open a pair. The buttons "same",
  "near-duplicate", "different", and "unsure" record a decision for that pair,
  together with the optional note entered at the time.
- The counter under the buttons shows how many pairs of the current report are
  decided for the current reviewer.
- Decisions are kept in the browser's localStorage under the keys
  `review-dashboard:reviewer` and `review-dashboard:decisions`. Each decision
  is stored under a key that combines the reviewer, the algorithm, the
  granularity, and the two pair ids, so decisions from different reviewers and
  reports do not collide. Decisions survive a page reload.

## Export and import

- "Export decisions" downloads a file named `review-decisions.json`:

```json
{
  "formatVersion": 1,
  "decisions": [
    {
      "reviewer": "...",
      "algorithm": "...",
      "granularity": "...",
      "left": "...",
      "right": "...",
      "decision": "same",
      "note": "..."
    }
  ]
}
```

  The `decision` value is one of "same", "near-duplicate", "different",
  "unsure".

- The import input reads such a file and merges its entries into the stored
  decisions, overwriting stored entries with the same key. Entries with an
  unknown decision value or missing fields are skipped and counted in the
  status message. Files with any other `formatVersion` value are rejected.

## Limits

localStorage belongs to a single browser on a single machine. It is not shared
with other browsers, other profiles, or other devices. Clearing site data
removes the stored decisions. To move decisions between machines or reviewers,
use export and import.

If localStorage is unavailable, for example when storage is blocked in the
browser, the dashboard still works for the current page, but decisions are not
saved and a message says so.
