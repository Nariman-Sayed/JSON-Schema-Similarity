# Initial Algorithm Contracts

**Status:** Draft — architecture and contracts design; provisional contracts implemented in the Core library with fake implementations milestone; realigned in the contract realignment
**Purpose:** Define provisional software boundaries for fingerprinting and similarity research.

## 1. Context

The software engineering team is developing the application foundation in
parallel with research into JSON Schema similarity.

The software foundation must be testable before the final algorithms and their
input/output representations are selected.

The contracts in this document describe responsibilities, not finalized
algorithm designs. They must be reviewed against research findings before
being treated as stable interfaces.

## 2. Fingerprinting Contract

### Responsibility

Define an application-facing operation that accepts a JSON Schema
representation and produces a fingerprint result. In the project direction this
operation is expressed as `fingerprint(schema) -> Fingerprint`.

### Contract (provisional)

- `IFingerprinter.Fingerprint(JsonSchemaDocument)` returns a `FingerprintResult`.
- `FingerprintResult` is either a success carrying an opaque `Fingerprint` or a
  failure carrying a `SchemaInputError`.
- `Fingerprint` derives from the abstract `Fingerprint` type and exposes
  `Representation`, a stable textual representation intended for external
  consumers. The internal representation of a fingerprint is not required to be
  text; the eventual research algorithm may store a different structure and
  produce `Representation` only when one is needed.

### Still undecided

- The exact schema input type.
- The internal fingerprint representation: a string, a structured value, a
  graph, or another representation.
- Whether the result requires metadata or an algorithm/version identifier.
- Whether fingerprints are comparable across algorithm versions.
- Whether the textual `Representation` is a stable wire format or only an
  informational value.

### Initial constraint

The application must not assume that a fingerprint is a canonical JSON Schema
or that matching fingerprints prove semantic equivalence unless research
establishes that property.

## 3. Similarity Contract

### Responsibility

Define an application-facing operation that evaluates similarity between two
inputs and returns a similarity result. In the project direction this operation
is expressed as `similarity(Fingerprint, Fingerprint) -> Percentage`.

### Contract (provisional)

- `ISimilarityComparer.Compare(Fingerprint, Fingerprint)` returns a
  `SimilarityResult`.
- The operation compares two fingerprints, not two original schemas. The
  project direction splits the work so that fingerprinting is done once per
  schema and each similarity comparison is cheap and independent of the size of
  the original schemas. This lowers the per-comparison cost but does not reduce
  the number of comparisons; reducing the number of pairwise comparisons is a
  separate concern (candidate generation or indexing) that no contract addresses
  yet.
- `SimilarityResult` is either a success carrying a numeric score or a failure
  carrying a `SimilarityError`.
- The score is a percentage in the range `0` through `100` inclusive, enforced
  by `SimilarityResult.Success`. The range and the numeric type are a contract
  decision, not a finalized research result. `decimal` was chosen so that
  base-10 percentages are represented exactly and range checks are unambiguous;
  its lower arithmetic performance was judged acceptable for the foundation and
  can be revisited with the research algorithm.

### Still undecided

- The exact comparison algorithm and what the score means.
- Whether a score should use a different scale or numeric type.
- How incompatible inputs and operation failures are represented.
  `SimilarityError.IncompatibleFingerprints` is a provisional placeholder for
  fingerprints whose representations cannot be compared, such as outputs of
  different algorithm versions.
- Whether similarity is symmetric and whether it satisfies any other
  mathematical properties.

### Initial constraint

The software foundation must not assign a meaning to similarity scores until
the research team defines and validates that meaning.

## 4. Fake Implementations

Fake implementations will be used to test application workflows while research
is ongoing.

They must:

- Produce deterministic, documented outcomes.
- Make it clear that they are test doubles, not research algorithms.
- Support tests for successful and unsuccessful workflows.
- Avoid implying that their output reflects real schema similarity.

Tests using fake implementations validate software behavior and integration
boundaries, not the scientific correctness or performance of the final
algorithms.

### Current Fake Behaviour (implemented in the Core library with fake implementations milestone, realigned in the contract realignment)

The fakes live in the `JsonSchemaSimilarity.Core` library, kept close to the
contracts they implement. A separate fakes or test-support project does not
provide a concrete benefit yet and can be introduced later if their use grows.

- `FakeFingerprinter` derives a deterministic token from the raw text using a
  simple non-cryptographic checksum. The checksum is FNV-1a-style, not standard
  byte-based FNV-1a: it iterates the UTF-16 code units (`char`) of the text, not
  its bytes, and accumulates them in a 32-bit unsigned integer with wrapping
  arithmetic. The same text always yields the same token, but different text can
  collide to the same token. It is a placeholder, not the final fingerprint, and
  a matching token must not be read as semantic equivalence.
- `FakeSimilarityComparer` compares two fingerprints produced by
  `FakeFingerprinter`. Equal tokens yield the maximum score (`100`); different
  tokens yield the minimum score (`0`). A fingerprint of any other type yields
  `SimilarityError.IncompatibleFingerprints`. The fake does not perform semantic
  JSON Schema comparison.
- Empty or whitespace-only schema input is reported as
  `SchemaInputError.EmptyInput` by `FakeFingerprinter`.
- Neither fake parses JSON syntax or applies JSON Schema validation. Malformed
  JSON text is treated as opaque input because rejecting invalid JSON syntax is
  the responsibility of the input boundary (for example, an HTTP request
  handler), not of these operations.

## 5. Application Boundary

Application workflows should depend on contracts rather than concrete
algorithm implementations.

The API should translate HTTP requests into application operations and map
application outcomes to HTTP responses. Algorithm logic should remain outside
the API layer.

The API is an input boundary for schemas and, when it accepts raw JSON in a
request, should validate JSON syntax before constructing a
`JsonSchemaDocument`. Successful JSON parsing must not be described as JSON
Schema validation.

The `JsonSchemaSimilarity.Api` project now implements this boundary for two
endpoints. It resolves `IFingerprinter` and `ISimilarityComparer` through
dependency injection, constructs `JsonSchemaDocument` values from the raw schema
text, and maps Core results to Problem Details responses. It rejects malformed
JSON in the HTTP request body (a transport concern) but treats the schema text
itself as opaque, consistent with the Core boundary. Error mappings are
provisional and documented in [docs/api.md](api.md).

The initial project structure and the location of the contracts and fake
implementations remain subject to review during implementation.

## 6. Minimum Software-Facing Requirements

The initial software foundation needs enough information to coordinate application workflows and test success and failure scenarios without depending on a finalized research algorithm.

### Fingerprinting Workflow

At the application boundary, a fingerprinting operation must accept the selected schema input representation and produce a result that the application can pass to subsequent operations when required.

The concrete schema input type, the internal fingerprint representation, and versioning metadata remain undecided. `Fingerprint.Representation` provides a stable text for external consumers.

### Similarity Workflow

A similarity operation must accept two fingerprints and return a result the application can handle without assuming an unvalidated scoring model.

The result carries a numeric score in a documented range (`0` through `100` inclusive) and can also represent failure.

### Errors and Failure Handling

The software foundation must distinguish unsuccessful operations from successful results so that application workflows and API responses can handle failures predictably.

`SchemaInputError` describes fingerprinting input problems (currently only empty or whitespace-only input). `SimilarityError` describes similarity failures (currently only incompatible fingerprints). The provisional HTTP mapping is: boundary validation and `SchemaInputError.EmptyInput` to `400 Bad Request`, and `SimilarityError.IncompatibleFingerprints` to `422 Unprocessable Entity` (see [docs/api.md](api.md)). Research-specific failure cases must be revisited when the algorithm contracts become clearer.

### Fake Implementations

Fake implementations must provide deterministic test scenarios for successful operations and expected failures. Their outputs must be explicitly identified as test data and must not imply scientific validity.

These requirements define the minimum software boundary; they do not finalize the research algorithms or their representations.

## 7. Open Research-Integration Questions

The following questions must be revisited when research findings become
available:

1. What internal representation does fingerprinting consume and produce, and is
   `Fingerprint.Representation` a stable wire format?
2. What guarantees, if any, does a fingerprint provide?
3. What does a similarity score mean, and how is it validated?
4. Which JSON Schema dialects and features are in scope?
5. How should algorithm versions and incompatible representations be handled?
6. What workload and evaluation criteria should guide performance decisions?

## 8. Acceptance Criteria for the Initial Contracts

Before implementation begins, the team should be able to explain:

- What each operation is responsible for.
- What information enters and leaves each operation at a conceptual level.
- Which decisions are provisional and why.
- How fake implementations can be replaced without rewriting application
  workflows.
- Which research questions could require changes to the contracts.

No final algorithm, scoring model, persistence strategy, or concurrency model
is selected by this document.

## 9. Implementation Status

The provisional contracts and fakes are implemented in the Core library:

- `src/JsonSchemaSimilarity.Core/Contracts/` defines `IFingerprinter`,
  `ISimilarityComparer`, `Fingerprint` (with `Representation`),
  `JsonSchemaDocument`, the result types, and the `SchemaInputError` and
  `SimilarityError` enums.
- `src/JsonSchemaSimilarity.Core/Fakes/` defines `FakeFingerprinter`,
  `FakeFingerprintValue`, and `FakeSimilarityComparer`.
- The result factories reject invalid values: `SimilarityResult.Success` rejects
  scores outside `0` to `100`, `FingerprintResult.Success` rejects null, and the
  `Failure` factories reject undefined enum values.
- `tests/JsonSchemaSimilarity.Core.Tests/` covers deterministic fingerprint
  vectors, score boundaries, null and undefined-value guards, the JSON-syntax
  boundary, similarity failure behavior, and implementation replaceability.

The API boundary is implemented for two endpoints:

- `src/JsonSchemaSimilarity.Api/` defines `POST /api/similarity/fingerprint` and
  `POST /api/similarity/compare`, request and response DTOs under `Contracts/`,
  and a dependency-injection composition root that registers
  `FakeFingerprinter` as `IFingerprinter` and `FakeSimilarityComparer` as
  `ISimilarityComparer`. See [docs/api.md](api.md).
- Successful operations return HTTP 200 with the fingerprint representation or
  the similarity score. Boundary validation and `SchemaInputError.EmptyInput`
  return HTTP 400, and `SimilarityError.IncompatibleFingerprints` returns HTTP
  422, as Problem Details.
- `tests/JsonSchemaSimilarity.Api.Tests/` covers both endpoints end-to-end.

No application workflow layer, persistence, or real research algorithm exists
yet. The open questions in section 7 remain open, and the schema input
representation and error-to-status mapping are provisional.