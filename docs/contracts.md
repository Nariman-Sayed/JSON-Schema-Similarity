# Initial Algorithm Contracts

**Status:** Draft — Day 2 design; provisional contracts implemented in Day 3
**Purpose:** Define provisional software boundaries for fingerprinting and
similarity research.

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
representation and produces a fingerprint result.

### Still undecided

- The exact schema input type.
- The fingerprint representation and whether it is a string, structured value,
  graph, or another representation.
- Whether the result requires metadata or an algorithm/version identifier.
- How invalid input and fingerprinting failures are represented.
- Whether fingerprints are comparable across algorithm versions.

### Initial constraint

The application must not assume that a fingerprint is a canonical JSON Schema
or that matching fingerprints prove semantic equivalence unless research
establishes that property.

## 3. Similarity Contract

### Responsibility

Define an application-facing operation that evaluates similarity between
two inputs and returns a similarity result.

### Still undecided

- Whether inputs are schemas, fingerprints, or another representation.
- Whether the result is a score, a classification, or a richer structure.
- Whether a score is normalized to a range such as 0 to 1 or 0 to 100.
- What the score means and how it should be interpreted.
- How incompatible inputs and operation failures are represented.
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

### Current Fake Behaviour (implemented in Day 3)

The current fakes live in the `JsonSchemaSimilarity.Core` library and operate on
`JsonSchemaDocument`, which carries raw JSON text.

- `FakeFingerprint` derives a deterministic token from the raw text using a
  simple FNV-1a-style checksum. The same text always yields the same token, but
  different text can collide to the same token. It is a placeholder, not the
  final fingerprint, and a matching token must not be read as semantic
  equivalence.
- `FakeSimilarity` compares the two inputs using ordinal raw-text equality.
  `Same` means the raw text matched exactly; it does not perform semantic JSON
  Schema comparison, and neither input is parsed or validated.
- Blank or whitespace-only input is reported as an `InvalidSchema` failure by
  both fakes.
- Neither fake parses JSON syntax or applies JSON Schema validation.

## 5. Application Boundary

Application workflows should depend on contracts rather than concrete
algorithm implementations.

The API should translate HTTP requests into application operations and map
application outcomes to HTTP responses. Algorithm logic should remain outside
the API layer.

The initial project structure and the location of the contracts and fake
implementations remain subject to review during implementation.

## 6. Minimum Software-Facing Requirements

The initial software foundation needs enough information to coordinate application workflows and test success and failure scenarios without depending on a finalized research algorithm.

### Fingerprinting Workflow

At the application boundary, a fingerprinting operation must accept the selected schema input representation and produce a result that the application can pass to subsequent operations when required.

The concrete schema input type, fingerprint representation, and versioning metadata remain undecided.

### Similarity Workflow

A similarity operation must accept the inputs required by the selected research approach and return a result that the application can handle without assuming an unvalidated scoring model.

The input representation and result semantics remain undecided.

### Errors and Failure Handling

The software foundation must distinguish unsuccessful operations from successful results so that application workflows and API responses can handle failures predictably.

The exact error types and mapping to HTTP status codes will be defined during implementation. Research-specific failure cases must be revisited when the algorithm contracts become clearer.

### Fake Implementations

Fake implementations must provide deterministic test scenarios for successful operations and expected failures. Their outputs must be explicitly identified as test data and must not imply scientific validity.

These requirements define the minimum software boundary; they do not finalize the research algorithms or their representations.

## 7. Open Research-Integration Questions

The following questions must be revisited when research findings become
available:

1. What representation does fingerprinting consume and produce?
2. Does similarity compare fingerprints, schemas, or another representation?
3. What guarantees, if any, does a fingerprint provide?
4. What does a similarity score mean, and how is it validated?
5. Which JSON Schema dialects and features are in scope?
6. How should algorithm versions and incompatible representations be handled?
7. What workload and evaluation criteria should guide performance decisions?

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

## 9. Implementation Status (Day 3)

The provisional contracts and fakes are implemented in the Core library:

- `src/JsonSchemaSimilarity.Core/Contracts/` defines `IFingerprint`, `ISimilarity`,
  `JsonSchemaDocument`, and the result, error, and classification types.
- `src/JsonSchemaSimilarity.Core/Fakes/` defines `FakeFingerprint` and
  `FakeSimilarity`.
- The result factories reject undefined enum values: `SimilarityResult.Success`
  rejects `SimilarityClassification.Unknown` and any undefined classification,
  while `SimilarityResult.Failure` and `FingerprintResult.Failure` reject
  undefined `SchemaInputError` values.
- `tests/JsonSchemaSimilarity.Core.Tests/` has 23 passing tests, and the solution
  builds with zero warnings and zero errors.

No API, application workflow layer, composition root, persistence, or real
research algorithm exists yet. The open questions in section 7 remain open.
