Status: Proposal - not decided

# Blaze Integration Options

This document records options for getting Blaze output into the .NET API. It
makes no benchmark or similarity-quality claim.

## 1. Verified facts

- **FACT** — The API accepts schemas as raw text. `FingerprintSchemaRequest`
  carries a `Schema` string, and its remarks say the schema "is carried as raw
  text" (`src/JsonSchemaSimilarity.Api/Contracts/FingerprintSchemaRequest.cs`,
  class remarks and `Schema` parameter).
- **FACT** — Both similarity endpoints construct a `JsonSchemaDocument` from that
  raw text and pass it to an `IFingerprinter`
  (`src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`,
  `Fingerprint` and `Compare`).
- **FACT** — The API composition root registers only an `IFingerprinter`,
  an `ISimilarityComparer`, and the algorithm registry. It has no Blaze
  dependency or precomputed-output loader
  (`src/JsonSchemaSimilarity.Api/Program.cs`, composition-root registrations).
- **FACT** — The guide for adding an algorithm leaves external preprocessing
  open: it says an algorithm that needs a step outside .NET must get its input
  from the raw text or from precomputed files, and that the wiring is an open
  decision (`docs/adding-an-algorithm.md`, "6. Input, preprocessing, and what the
  tests do not tell you").
- **FACT** — The Blaze findings record the tested commit as
  `a5a019aa49139e7cd21accd52ad2c65f66afff16` and the tool as
  `contrib/canonicalize`
  (`docs/research/blaze-canonicalization/BLAZE_FINDINGS.md`, "1. Environment";
  `docs/research/blaze-canonicalization/BLAZE_COMMIT.txt`).
- **FACT** — At that commit, Draft 3 `canonicalize` output was observed as a
  numbered node graph under `definitions`, with references as edges
  (`BLAZE_FINDINGS.md`, "2. What `canonicalize` does to a Draft 3 schema
  (observed)").
- **FACT** — The findings record the mentor's report that the node-and-edge form
  is available on Blaze `main` for Draft 3 and Draft 4, with Draft 6 in a pull
  request (`BLAZE_FINDINGS.md`, "1. Environment", note beginning "According to
  Juan", and "4. Other drafts (observed at commit `a5a019a`)").
- **FACT** — At the tested commit, Draft 4 and later schemas did not produce the
  numbered node-and-edge form; they produced a single normalised schema
  (`BLAZE_FINDINGS.md`, "4. Other drafts (observed at commit `a5a019a`)").
- **FACT** — All recorded Blaze results come from that one pinned commit
  (`BLAZE_FINDINGS.md`, "1. Environment", closing note; `BLAZE_COMMIT.txt`).
- **FACT** — The dataset schemas declare JSON Schema Draft 2020-12, for example
  `docs/research/dataset/schemas/address-inline.json` (`$schema` field).
- **FACT** — The node serialization format produced by `serialize_nodes.py` has
  not been agreed with the fingerprinting owner
  (`BLAZE_FINDINGS.md`, "6. Open questions", item 5, and "8. Node serialization
  (`serialize_nodes.py`)").

## 2. How Blaze output could reach the .NET API

**PROPOSAL** — Three integration shapes are considered. None is implemented.

| Option | Sketch | Trade-offs |
| --- | --- | --- |
| **PROPOSAL** — Precomputed files | Run Blaze offline over a dataset with a pinned commit; store the resulting per-schema artifacts; the .NET API loads the artifact it needs. | No Blaze runtime dependency in the API and easy to reproduce from the pinned commit and command. Artifacts must be regenerated when schemas or Blaze change, and the API needs a way to map raw schema text to an artifact. |
| **PROPOSAL** — Invoke the Blaze CLI | The .NET process runs the Blaze `canonicalize` binary, directly or as a child process, for each request or batch. | Always uses the installed tool and needs no duplicate artifacts. Adds process-management and error-handling concerns, requires the Blaze binary in every environment, and makes requests depend on an external executable. |
| **PROPOSAL** — Container to regenerate files | A container image with the pinned Blaze build regenerates the precomputed artifacts; the API continues to consume files. | Reproducible toolchain and isolation from the host. The image and its build inputs need maintenance, and the artifacts remain a snapshot rather than a live result. |

- **PROPOSAL** — Prefer precomputed files plus a container that regenerates them
  for the experiments. This keeps Blaze out of the request path while making the
  generation step reproducible.
- **PROPOSAL** — Record the Blaze commit, the exact command, and the input
  artifact identity with every generated result.

## 3. Raw schema text versus file-keyed artifacts

- **FACT** — The API receives raw schema text, not a dataset file name
  (`src/JsonSchemaSimilarity.Api/Contracts/FingerprintSchemaRequest.cs`, class
  remarks; `src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`,
  `Fingerprint` and `Compare`).
- **PROPOSAL** — A precomputed-file approach would naturally key artifacts by
  dataset file name or dataset identifier, which the API does not receive. This
  creates a lookup problem for arbitrary request text.

**PROPOSAL** — Options for resolving the raw text to an artifact:

| Option | Sketch | Trade-offs |
| --- | --- | --- |
| **PROPOSAL** — Hash lookup of the text | Compute a hash of the raw schema text and use it as the artifact key. | Requires no API contract change and works for any text. Exact-text hashing means whitespace, property-order, or formatting differences miss the artifact, and normalization would need its own agreed rule. |
| **PROPOSAL** — Add a `schemaId` field | Require the request to carry the dataset file name or a stable schema identifier. | Gives a direct lookup and makes the dataset relationship explicit. Changes the API contract, requires callers to know identifiers, and narrows the endpoint to dataset-backed schemas. |
| **PROPOSAL** — Invoke the CLI | Generate the Blaze output from the supplied text at request time. | Needs no key mapping and works for arbitrary text. Carries the runtime and operational costs listed in section 2. |

- **PROPOSAL** — Do not decide the lookup shape until the request contract and
  the dataset sharing terms are agreed.

## 4. Draft mismatch

- **FACT** — The dataset schemas declare Draft 2020-12, while the observed
  node-and-edge output in the findings is for Draft 3 at the pinned commit
  (`docs/research/dataset/schemas/address-inline.json`, `$schema` field;
  `BLAZE_FINDINGS.md`, "2. What `canonicalize` does to a Draft 3 schema
  (observed)").
- **FACT** — The findings record that Draft 3 and Draft 4 were reported as
  available in the node-and-edge form on Blaze `main`, and that Draft 4 and later
  did not produce that form at the older tested commit
  (`BLAZE_FINDINGS.md`, "1. Environment" and "4. Other drafts (observed at commit
  `a5a019a`)").
- **PROPOSAL** — Do not assume that Draft 2020-12 inputs produce the same graph
  form as Draft 3. Confirm the current behaviour on Blaze `main` before choosing
  a dataset-to-artifact pipeline.
- **PROPOSAL** — If experiments must start before 2020-12 support is confirmed,
  use a Draft 3 or Draft 4 subset and state that choice with every result.
- **PROPOSAL** — Record the pinned Blaze commit with every generated result and
  artifact; a result without its commit is not reproducible.

## 5. Node serialization contract

- **FACT** — The first node serialization is Draft 3 graph form only, and its
  output format (JSON with `root` and `nodes`) has not been agreed with the
  fingerprinting owner (`BLAZE_FINDINGS.md`, "6. Open questions", item 5, and
  "8. Node serialization (`serialize_nodes.py`)").
- **PROPOSAL** — Agree a versioned serialization contract with the
  fingerprinting owner before the .NET layer consumes node strings. It should
  state the draft coverage, how node numbers are excluded, how edge labels and
  `required` are represented, how cycles are marked, and which normalization
  applies to which draft.
- **PROPOSAL** — Keep this serialization outside the Core contracts until the
  format is agreed; the Core `Fingerprint` contract should not commit to a Blaze
  wire format.

## 6. Open questions

**PROPOSAL** — Questions for the Blaze owner:

1. Which drafts produce the node-and-edge form on current Blaze `main`, and at
   which commit?
2. Is the Draft 2020-12 behaviour available, and is `canonicalize` stable and
   idempotent for it?
3. What is the supported way to build and invoke Blaze in a container or CI, and
   what distribution terms apply?
4. Which commit, command, and draft should be recorded alongside results?

**PROPOSAL** — Questions for the mentor:

1. Given that the dataset schemas are Draft 2020-12, should experiments target
   Draft 2020-12 output, a Draft 3 or Draft 4 subset, or wait for 2020-12
   support?
2. Is the precomputed-files-plus-regeneration-container approach acceptable for
   the experiments?
3. Should the API identify artifacts by a hash of the raw text, by an explicit
   `schemaId`, or by invoking Blaze at request time?

**PROPOSAL** — Questions for the fingerprinting owner:

1. What node serialization format and version should the .NET layer consume?
2. How should edge labels, `required`, shared nodes, and cycles be represented?
3. Which draft-specific normalizations are required?

## 7. Process based wrapper in .NET

**FACT** - A process based wrapper now exists as a class library,
`src/JsonSchemaSimilarity.Blaze` (net10.0, with a project reference to Core
only). Core and the API are unchanged. The library contains:

- `IBlazeCanonicalizer.Canonicalize(string schemaJson)`, which returns a
  `BlazeCanonicalizationResult` with the canonical JSON text, the detected
  `$schema` value as written in the input, and the `BlazeCommit` text from the
  options when it was set.
- `BlazeCanonicalizerOptions` with `ExecutablePath`, an `Arguments` template
  (default `{input}`, where `{input}` is replaced by the quoted path of the
  schema file the runner writes), a `Timeout` (default 30 seconds),
  `SupportedDrafts` (default Draft 3, Draft 4, Draft 6, Draft 7, 2019-09, and
  2020-12, the drafts that the verification run in section 7.1 canonicalized),
  and an optional `BlazeCommit`.
- `IProcessRunner` with a real implementation that writes the schema text to a
  temporary file, starts the executable, captures standard output and standard
  error, applies the timeout, kills the process on timeout, and deletes the
  temporary file. Unit tests use a fake runner.
- Typed exceptions deriving from `BlazeException`: `UnsupportedDraftException`
  (the `$schema` member is missing or declares an unsupported draft; the
  message names the detected value, or states that the `$schema` is missing,
  and lists the supported drafts), `InvalidSchemaException` (the text is not
  JSON, or the JSON root is not an object), `BlazeNotFoundException`,
  `BlazeFailedException` (carries the exit code and standard error), and
  `BlazeTimeoutException`.
- `CanonicalizingFingerprinter`, a decorator over `IFingerprinter`. It
  canonicalizes first and passes the canonical JSON text, not the original
  text, to an inner fingerprinter. `BlazeException` instances are not mapped to
  `FingerprintResult`, because `SchemaInputError` currently has one value
  (`EmptyInput`) and Core stays unchanged. The exceptions propagate to the
  caller.

**FACT** - The command shape follows `run_all.sh`: the canonicalize binary is
called with one argument, the path of a schema file, and the canonical JSON is
read from standard output. No command line flags are assumed. The argument
template is configurable through the options.

**FACT** - Draft detection reads the `$schema` member of the input document,
ignores a trailing `#`, and treats `http` and `https` the same. A missing or
non string `$schema` raises `UnsupportedDraftException`, and the message states
that the `$schema` is missing.

**FACT** - The end-to-end tests feed copies of the `01-basic`, `21-draft04`,
and `27-d04-shared-ref` input and `.canonical.json` pairs from
`docs/research/blaze-canonicalization/schemas/` through the fake runner. The
canonical copies are the stored fixtures for the pinned commit `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`
(`BLAZE_COMMIT.txt`). The end-to-end tests pair the decorator with
the MinHash worked example from Core and assert success and determinism only.

**FACT** - Juan offered a fallback if the wrapper cannot be used: a
`canonicalize` command in his CLI. This fallback is not implemented.

**FACT** - The wrapper was run against a real Blaze binary built from the pinned
commit `4ae44feca874fa8476f52fbbbb07dd787bf17d9f` (Ubuntu 22.04 in WSL, GCC 13,
`Release`, target `sourcemeta_blaze_contrib_canonicalize`). The test
`BlazeBinaryIntegrationTests` runs only when `JSS_BLAZE_PATH` is set and asserts
success, the detected draft, and determinism. Results of that run are recorded in
section 7.1. Passing this test shows the wrapper invokes the tool and reads its
output. It does not show that the canonical output is the right input for a
similarity metric.

### 7.1 Verification runs

- **FACT** - The real binary reproduces every stored canonical fixture. Command,
  run from `docs/research/blaze-canonicalization`:
  `BLAZE=<repo>/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize bash run_all.sh`.
  Result: `SAME=28 DIFF=0` for the 28 input and `.canonical.json` pairs in
  `schemas/`. `BLAZE_COMMIT.txt` records the pinned commit
  `4ae44feca874fa8476f52fbbbb07dd787bf17d9f`, which is the commit that was built
  and run here.
- **FACT** - `BlazeBinaryIntegrationTests` passes against that binary. Command,
  run in WSL Ubuntu 22.04 with .NET SDK 10.0.404:
  `JSS_BLAZE_PATH=<repo>/third_party/blaze/build/contrib/sourcemeta_blaze_contrib_canonicalize dotnet test tests/JsonSchemaSimilarity.Blaze.Tests/JsonSchemaSimilarity.Blaze.Tests.csproj -c Release --filter 'FullyQualifiedName~BlazeBinaryIntegrationTests'`.
  Result: 1 passed, 0 failed. The test asserts the detected draft, a non-empty
  canonical text, and that two runs return the same text.
- **FACT** - `run_all.sh` has CRLF line endings in a Windows checkout and fails
  under bash with `$'\r': command not found`. The run above used a copy with the
  carriage returns stripped (`sed 's/\r$//' run_all.sh`). The script itself was
  not changed.
- **FACT** - The API exposes the wrapper at `POST /api/similarity/canonicalize`
  through `src/JsonSchemaSimilarity.Api/Endpoints/BlazeEndpoints.cs`. The request
  body is `{ "schema": "<raw text>" }` and the response body is
  `{ "canonicalJson": "...", "detectedSchema": "...", "blazeCommit": null }`.
  The endpoint is composed only when the `Blaze` configuration section provides
  an executable path; with no path the canonicalizer throws
  `BlazeNotFoundException` and the response is 503. The fingerprint and compare
  endpoints do not depend on Blaze.
- **FACT** - `src/JsonSchemaSimilarity.Api/Infrastructure/BlazeExceptionHandler.cs`
  maps the typed wrapper failures to ProblemDetails:

  | Exception | Status |
  | --- | --- |
  | `InvalidSchemaException` | 400 |
  | `UnsupportedDraftException` | 422 |
  | `BlazeNotFoundException` | 503 |
  | `BlazeTimeoutException` | 504 |
  | `BlazeFailedException` | 502 |

  The global ProblemDetails customization replaces the detail of every 5xx
  response with a generic message, so standard error and filesystem paths are not
  returned to clients. `BlazeCanonicalizeEndpointTests` checks each mapping and
  the `application/problem+json` content type.

**PROPOSAL** - Not recorded yet: the table of drafts Menna is preparing. The
`SupportedDrafts` default now lists the drafts the pinned binary canonicalized in
the verification run (section 7.1) and can be changed through the options.

**PROPOSAL** - Nothing beyond the wrapper is decided. How the wrapper reaches
the request path, which drafts the experiments target, and the node
serialization contract remain open (sections 2 to 6).
