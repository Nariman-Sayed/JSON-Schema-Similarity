# HTTP API

**Status:** Provisional. The endpoints, request/response contracts, and error
mappings are a first vertical slice and may change as research and requirements
become clearer.

## 1. Purpose and Scope

`JsonSchemaSimilarity.Api` is a minimal ASP.NET Core Web API that exposes the
current Core workflow over HTTP:

1. Fingerprint a schema.
2. Compare two schemas, using the current fingerprinting and similarity
   abstractions.
3. List the registered algorithms.
4. Fingerprint a schema once and store the fingerprint.
5. Retrieve, delete, and compare stored fingerprints by identifier.

The API validates the HTTP boundary, constructs Core input objects, and maps Core
results to HTTP responses. It contains no algorithm logic and delegates to
`IFingerprinter` and `ISimilarityComparer`, which are registered through
dependency injection. The current registrations are the fake implementations
(`FakeFingerprinter`, `FakeSimilarityComparer`); they are development and test
placeholders, not research algorithms.

Out of scope for this slice: durable persistence beyond the process, a list
endpoint for stored fingerprints, authentication, caching, background
processing, a real JSON Schema parser or validator, and real similarity
algorithms. The fingerprint store is in-memory and process-local; entries are
lost on restart.

## 2. Endpoints

### 2.1 Fingerprint a schema

`POST /api/similarity/fingerprint`

Request body:

```json
{
  "schema": "{\"type\":\"object\"}"
}
```

- `schema` (string, required): the schema as raw text. It must be non-empty.
- `algorithm` (string, optional): name of the algorithm to use. Defaults to
  `"fake"` when omitted (or null/empty/whitespace). Matching is
  case-insensitive.
- `includeMetrics` (boolean, optional): when `true`, the response includes an
  optional experimental `metrics` object. When omitted, null, or `false`, the
  response contains no `metrics` property at all.

Success response `200 OK` (for the request above):

```json
{
  "representation": "fake-fnv1a:9abfc9b4"
}
```

- `representation` (string): the fingerprint's textual representation as produced
  by the fingerprinter. With the fake implementation it is a deterministic
  placeholder token derived from the schema text, so the exact value depends on
  the input. It is **not** a real schema fingerprint, and equal representations
  must not be read as proof of semantic JSON Schema equivalence.
- `metrics` (object, optional): present only when `includeMetrics` is `true`.
  The object is experimental and exists only at the HTTP API boundary; it is not
  part of the Core contracts.
  - `metrics.representationSizeBytes` (integer): the UTF-8 byte count of the
    textual `representation`. This is the length of the representation text, and
    it is **not** necessarily the fingerprint's in-memory or storage size; an
    implementation may store its fingerprint in a different form.
  - `metrics.fingerprintMilliseconds` (number): the wall-clock duration of the
    single fingerprint call in the API layer. There is no warm-up or repetition,
    so this is **not** a benchmark and must not be used for performance claims or
    algorithm comparisons.

### 2.2 Compare two schemas

`POST /api/similarity/compare`

Request body:

```json
{
  "leftSchema": "{\"type\":\"object\"}",
  "rightSchema": "{\"type\":\"array\"}"
}
```

- `leftSchema` (string, required): the first schema as raw text; non-empty.
- `rightSchema` (string, required): the second schema as raw text; non-empty.
- `algorithm` (string, optional): name of the algorithm to use. Defaults to
  `"fake"` when omitted (or null/empty/whitespace). Matching is
  case-insensitive. The same algorithm is used for both schemas.
- `includeMetrics` (boolean, optional): when `true`, the response includes an
  optional experimental `metrics` object. When omitted, null, or `false`, the
  response contains no `metrics` property at all.

The API fingerprints each schema with `IFingerprinter`, compares the resulting
fingerprints with `ISimilarityComparer`, and returns the similarity result.

Success response `200 OK` (for the request above):

```json
{
  "score": 0
}
```

- `score` (number, decimal): the current similarity score in the range `0`
  through `100` inclusive. With the fake implementation it is `100` when the fake
  tokens match exactly and `0` otherwise; the two schemas above are different, so
  the example returns `0`. Comparing two identical schema texts returns `100`. It
  is **not** a semantic similarity measure and must not be presented as a research
  result.
- `metrics` (object, optional): present only when `includeMetrics` is `true`.
  The object is experimental and exists only at the HTTP API boundary; it is not
  part of the Core contracts.
  - `metrics.leftRepresentationSizeBytes` and
    `metrics.rightRepresentationSizeBytes` (integer): the UTF-8 byte counts of
    the left and right textual representations. These are the lengths of the
    representation texts, and they are **not** necessarily the fingerprints'
    in-memory or storage sizes; an implementation may store its fingerprints in a
    different form.
  - `metrics.fingerprintMilliseconds` (number): the combined wall-clock duration
    of both fingerprint calls in the API layer. There is no warm-up or repetition,
    so this is **not** a benchmark and must not be used for performance claims or
    algorithm comparisons.
  - `metrics.compareMilliseconds` (number): the wall-clock duration of the single
    comparison call in the API layer. It has the same experimental, non-benchmark
    caveats as the fingerprint timing.

Error responses (including `400` and `422`) never include `metrics`, even when
`includeMetrics` is `true`.

### 2.3 List algorithms

`GET /api/similarity/algorithms`

No request body. Success response `200 OK`:

```json
{
  "default": "fake",
  "algorithms": ["fake", "minhash"]
}
```

- `default` (string): the name of the algorithm used when a request omits
  `algorithm`.
- `algorithms` (array of strings): the names of all registered algorithms, sorted
  with `StringComparer.OrdinalIgnoreCase`. The order is therefore stable and does
  not depend on registration order. The "Unknown algorithm" `400` response lists
  the names in this same order.

### 2.3 Health check

`GET /health` uses the built-in ASP.NET Core health checks (with no custom
checks) and returns `200 OK` with the default plain-text body `Healthy`. It does
not exercise the similarity workflow and accepts only `GET`; other methods are
rejected with `405 Method Not Allowed`.

### 2.4 Stored fingerprints

The API can fingerprint a schema once, keep the fingerprint in an in-memory
store, and later compare stored fingerprints by identifier. The store is
process-local and not durable: entries are lost on restart. It never stores the
schema text.

#### 2.4.1 Store a fingerprint

`POST /api/similarity/fingerprints`

Request body:

```json
{
  "schema": "{\"type\":\"object\"}",
  "algorithm": "fake"
}
```

- `schema` (string, required): the schema as raw text; non-empty.
- `algorithm` (string, optional): name of the algorithm to use. Defaults to
  `"fake"` when omitted (or null/empty/whitespace). Matching is case-insensitive,
  and the name is stored as supplied after defaulting.
- `includeMetrics` is accepted through the shared request type but is not used by
  the store endpoints.

Success response `201 Created` with a `Location` header pointing at the stored
entry:

```json
{
  "id": "3f1c2b4a-5d6e-4f70-8a91-0b2c3d4e5f60",
  "algorithm": "fake",
  "representation": "fake-fnv1a:9abfc9b4",
  "createdUtc": "2026-11-06T12:00:00+00:00"
}
```

- `id` (GUID): the server-generated identifier.
- `algorithm` (string): the algorithm name stored with the entry.
- `representation` (string): the fingerprint's textual representation.
- `createdUtc` (timestamp): the UTC creation time.

Storing the same schema twice creates two independent entries with different
identifiers.

#### 2.4.2 Retrieve a stored fingerprint

`GET /api/similarity/fingerprints/{id:guid}`

Returns `200 OK` with the same body shape as the store response, or `404 Not
Found` when the identifier is unknown. A path segment that is not a GUID does
not match the route and also returns `404 Not Found`.

#### 2.4.3 Delete a stored fingerprint

`DELETE /api/similarity/fingerprints/{id:guid}`

Returns `204 No Content` when the entry existed, or `404 Not Found` when it did
not. Deleting an entry frees its capacity and size budget.

#### 2.4.4 Compare stored fingerprints

`POST /api/similarity/fingerprints/compare`

Request body:

```json
{
  "leftId": "3f1c2b4a-5d6e-4f70-8a91-0b2c3d4e5f60",
  "rightId": "8a7b6c5d-4e3f-4a2b-9c1d-0e1f2a3b4c5d"
}
```

Success response `200 OK`:

```json
{
  "score": 100,
  "algorithm": "fake"
}
```

The endpoint uses the comparer registered for the stored algorithm and does not
fingerprint either schema again. Both entries must use the same algorithm,
compared case-insensitively; otherwise the response is `422 Unprocessable
Entity` and the Problem Details detail names both identifiers and algorithms.
An unknown identifier returns `404 Not Found`. If the stored algorithm is no
longer registered, the response is also `422 Unprocessable Entity`.

#### 2.4.5 Store limits

The store has three configurable limits, with these defaults:

| Limit | Default | Meaning |
| --- | --- | --- |
| `MaxEntries` | 1,000 | Maximum number of stored entries. |
| `MaxTotalBytes` | 64 MiB | Maximum summed UTF-8 byte count of all representations. |
| `MaxEntryBytes` | 2 MiB | Maximum UTF-8 byte count of one representation. |

Sizes are the UTF-8 byte counts of the textual representations, not in-memory
or storage measurements. A full store returns `503 Service Unavailable` with
Problem Details title `"Fingerprint store is full"`; an entry above the
per-entry limit returns `413 Payload Too Large`. Existing entries are never
evicted. There is no list endpoint for stored fingerprints in this slice.

### 2.5 Experiment UI

`GET /` serves a small experiment page from the API's own origin. It has two
schema editors, an algorithm selector filled from `GET
/api/similarity/algorithms`, example pairs, fingerprint and compare actions, and
an optional size/timing display. The metrics are single-call timings, not a
benchmark. Run `dotnet run --project src/JsonSchemaSimilarity.Api` and open
http://localhost:5080/ (the `http` launch profile). The UI uses only same-origin
requests and has no external dependencies.

### 2.6 Canonicalize a schema with Blaze

`POST /api/similarity/canonicalize` runs the external Blaze `canonicalize`
executable on the schema text and returns its output. The endpoint is a wrapper
surface; it is not a similarity operation and it does not select an algorithm.

Request body:

```json
{ "schema": "{\"$schema\":\"http://json-schema.org/draft-04/schema#\",\"type\":\"object\"}" }
```

Successful response (`200 OK`):

```json
{ "canonicalJson": "...", "detectedSchema": "http://json-schema.org/draft-04/schema#", "blazeCommit": null }
```

`detectedSchema` is the `$schema` value as written in the input. `blazeCommit` is
the configured provenance text, or null when it was not configured; it is not
read from the binary. The tool is configured through the `Blaze` configuration
section (`ExecutablePath`, `Arguments`, `Timeout`, `SupportedDrafts`,
`BlazeCommit`). With no executable path the call returns `503`.

## 3. Error Behavior

All error responses use Problem Details (`application/problem+json`, RFC 7807).
Stack traces, secrets, and internal exception details are never returned.

| Condition | Status | Notes |
| --- | --- | --- |
| `schema` missing or blank (fingerprint) | `400 Bad Request` | Boundary validation. |
| `schema` missing or blank (canonicalize) | `400 Bad Request` | Boundary validation. |
| Blaze: schema text is not a JSON object | `400 Bad Request` | Problem Details title "Invalid schema". |
| Blaze: `$schema` missing or not in `SupportedDrafts` | `422 Unprocessable Entity` | Problem Details title "Unsupported schema draft". |
| Blaze: executable not found | `503 Service Unavailable` | Problem Details title "Blaze canonicalizer unavailable". |
| Blaze: process timed out | `504 Gateway Timeout` | Problem Details title "Blaze canonicalizer timed out". |
| Blaze: non-zero exit code | `502 Bad Gateway` | Problem Details title "Blaze canonicalizer failed"; the 5xx detail is replaced with a generic message. |
| `leftSchema`/`rightSchema` missing or blank (compare) | `400 Bad Request` | Boundary validation. |
| Malformed JSON in the HTTP request body | `400 Bad Request` | Rejected by the framework before binding; mapped to Problem Details. |
| Request body is the literal JSON `null` | `400 Bad Request` | The body is required and must deserialize to the request object; rejected before the endpoint runs. |
| Schema input failure from Core (`SchemaInputError`, currently `EmptyInput`) | `400 Bad Request` | Mapped from the Core result. |
| Unknown `algorithm` name | `400 Bad Request` | Problem Details with title "Unknown algorithm"; detail lists the available names. |
| Comparison failure from Core (`SimilarityError.IncompatibleFingerprints`) | `422 Unprocessable Entity` | The fingerprints cannot be compared by the configured comparer. |
| Stored fingerprint id not found (`GET`, `DELETE`, or compare) | `404 Not Found` | Problem Details title `"Fingerprint not found"`. |
| Malformed stored fingerprint id | `404 Not Found` | The `{id:guid}` route constraint does not match. |
| Compare stored fingerprints from different algorithms | `422 Unprocessable Entity` | Problem Details title `"Incompatible fingerprints"`; detail names both ids and algorithms. |
| Stored fingerprint representation exceeds the per-entry limit | `413 Payload Too Large` | Problem Details title `"Fingerprint too large"`. |
| Fingerprint store is full | `503 Service Unavailable` | Problem Details title `"Fingerprint store is full"`. |
| Unknown route | `404 Not Found` | Problem Details via status code pages. |
| `GET` on a `POST`-only route | `405 Method Not Allowed` | Framework default Problem Details; the response advertises the allowed method in the `Allow` header (for example `Allow: POST`). |
| `POST` on a `GET`-only route | `405 Method Not Allowed` | Framework default Problem Details; the response advertises the allowed method in the `Allow` header (for example `Allow: GET`). |
| Request body larger than the limit | `413 Payload Too Large` | Kestrel limit of 1 MiB per request. |
| Unexpected server error | `500 Internal Server Error` | Problem Details without internal details. |

The `413` limit is enforced by Kestrel at the server level: it returns the
framework's default Problem Details body rather than the body produced by this
API's exception handler, and it is therefore not exercised by the
`WebApplicationFactory` integration tests (it was verified manually against real
Kestrel).

### Malformed HTTP JSON versus schema content

These are different concerns:

- **Malformed JSON in the HTTP request body** is rejected by the API with
  `400 Bad Request`. This is a transport-level concern handled at the HTTP
  boundary.
- **Malformed JSON in the schema text** (the value of `schema`, `leftSchema`, or
  `rightSchema`) is opaque input. The Core boundary treats schema content as raw
  text and does not parse or validate it, so such text is accepted. Introducing
  JSON syntax or JSON Schema semantic validation is a separate decision and is
  not part of this slice.

## 4. Running the API Locally

From the repository root:

```
dotnet run --project src/JsonSchemaSimilarity.Api
```

The `http` launch profile listens on `http://localhost:5080`.

Bash (Git Bash, Linux, macOS):

```bash
curl -sS -X POST http://localhost:5080/api/similarity/fingerprint \
  -H 'Content-Type: application/json' \
  -d '{"schema":"{\"type\":\"object\"}"}'

curl -sS -X POST http://localhost:5080/api/similarity/compare \
  -H 'Content-Type: application/json' \
  -d '{"leftSchema":"{\"type\":\"object\"}","rightSchema":"{\"type\":\"array\"}"}'
```

PowerShell:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/similarity/fingerprint `
  -ContentType 'application/json' `
  -Body '{"schema":"{\"type\":\"object\"}"}'

Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/similarity/compare `
  -ContentType 'application/json' `
  -Body '{"leftSchema":"{\"type\":\"object\"}","rightSchema":"{\"type\":\"array\"}"}'
```

With the current fake implementations the fingerprint request returns
`{"representation":"fake-fnv1a:9abfc9b4"}` and the compare request returns
`{"score":0}`.

## 5. Running the API Integration Tests

From the repository root:

```
dotnet test tests/JsonSchemaSimilarity.Api.Tests
```

The tests use `WebApplicationFactory<Program>` to exercise the endpoints
end-to-end. They cover successful fingerprinting and comparison, boundary
validation, malformed HTTP JSON, missing fields, consistent Problem Details
responses, dependency injection, and a deterministic comparison failure produced
by a test double.

Each test class shares a single `WebApplicationFactory<Program>` host through
`IClassFixture`; tests that replace the registered implementations build a
dedicated host with `WithWebHostBuilder`.

## 6. Current Limitations

- The registered implementations are fakes. Their output has no scientific
  meaning and does not reflect real JSON Schema similarity.
- The schema input representation is raw text and is provisional.
- The API does not parse or validate JSON Schema semantics.
- The canonicalize endpoint needs an external Blaze executable and is invoked at
  request time. It does not produce Menna's node serialization format, and its
  output does not feed the fingerprint or compare endpoints.
- No candidate generation, indexing, or comparison-reduction strategy exists.
  Fingerprinting once per schema reduces the per-comparison cost, but the number
  of pairwise comparisons is unchanged; reducing it remains a separate research
  concern, along with the fingerprint and similarity algorithms themselves.
