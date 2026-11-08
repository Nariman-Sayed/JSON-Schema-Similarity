# HTTP API

**Status:** Provisional. The endpoints, request/response contracts, and error
mappings are a first vertical slice and may change as research and requirements
become clearer.

## 1. Purpose and Scope

`JsonSchemaSimilarity.Api` is a minimal ASP.NET Core Web API that exposes the
current Core workflow over HTTP through three operations:

1. Fingerprint a schema.
2. Compare two schemas, using the current fingerprinting and similarity
   abstractions.
3. List the registered algorithms.

The API validates the HTTP boundary, constructs Core input objects, and maps Core
results to HTTP responses. It contains no algorithm logic and delegates to
`IFingerprinter` and `ISimilarityComparer`, which are registered through
dependency injection. The current registrations are the fake implementations
(`FakeFingerprinter`, `FakeSimilarityComparer`); they are development and test
placeholders, not research algorithms.

Out of scope for this slice: persistence, authentication, caching, background
processing, a real JSON Schema parser or validator, and real similarity
algorithms.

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

### 2.4 Experiment UI

`GET /` serves a small experiment page from the API's own origin. It has two
schema editors, an algorithm selector filled from `GET
/api/similarity/algorithms`, example pairs, fingerprint and compare actions, and
an optional size/timing display. The metrics are single-call timings, not a
benchmark. Run `dotnet run --project src/JsonSchemaSimilarity.Api` and open
http://localhost:5080/ (the `http` launch profile). The UI uses only same-origin
requests and has no external dependencies.

## 3. Error Behavior

All error responses use Problem Details (`application/problem+json`, RFC 7807).
Stack traces, secrets, and internal exception details are never returned.

| Condition | Status | Notes |
| --- | --- | --- |
| `schema` missing or blank (fingerprint) | `400 Bad Request` | Boundary validation. |
| `leftSchema`/`rightSchema` missing or blank (compare) | `400 Bad Request` | Boundary validation. |
| Malformed JSON in the HTTP request body | `400 Bad Request` | Rejected by the framework before binding; mapped to Problem Details. |
| Request body is the literal JSON `null` | `400 Bad Request` | The body is required and must deserialize to the request object; rejected before the endpoint runs. |
| Schema input failure from Core (`SchemaInputError`, currently `EmptyInput`) | `400 Bad Request` | Mapped from the Core result. |
| Unknown `algorithm` name | `400 Bad Request` | Problem Details with title "Unknown algorithm"; detail lists the available names. |
| Comparison failure from Core (`SimilarityError.IncompatibleFingerprints`) | `422 Unprocessable Entity` | The fingerprints cannot be compared by the configured comparer. |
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
- No candidate generation, indexing, or comparison-reduction strategy exists.
  Fingerprinting once per schema reduces the per-comparison cost, but the number
  of pairwise comparisons is unchanged; reducing it remains a separate research
  concern, along with the fingerprint and similarity algorithms themselves.
