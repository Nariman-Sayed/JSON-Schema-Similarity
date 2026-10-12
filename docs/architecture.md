# Initial Software Architecture

**Status:** Draft - Day 2 design; implementation status updated after the pre-Day 4 contract realignment

**Last updated:** Pre-Day 4 contract realignment

## 1. Purpose

This document describes the proposed software boundary for the JSON Schema
Similarity project.

The goal is to develop a testable software foundation independently of the
ongoing fingerprinting and similarity research.

The architecture must allow research implementations to be integrated without
unnecessary changes to the API and application workflows.

This document describes a proposed design. A proposal is not considered
implemented until the corresponding code exists and has been verified.

## 2. Current Technology Choice

- Language: C#
- Backend framework: ASP.NET Core
- Target framework: .NET 10

The software engineering team has chosen C# and ASP.NET Core for the initial
software foundation. This reflects the team's current direction and does not
imply formal approval by the external mentor.

### Research Integration Compatibility

The external mentor confirmed that the software engineering team may choose
the language and framework it is most comfortable with. He also indicated
that C++ research tooling can be invoked through a command-line interface
(CLI) or integrated through native addons if needed.

The initial software foundation will use C# and ASP.NET Core. The integration
mechanism for any C++ research components remains undecided until the actual
research implementation and its performance requirements are understood.

The application should isolate research-specific integration behind
well-defined contracts so that the integration mechanism can be changed
without unnecessarily affecting application workflows.

## 3. Proposed Components

### 3.1 API

Responsibilities:

- Expose HTTP endpoints.
- Validate HTTP request structure and map requests to application operations.
- Register application services and implementations through dependency injection.
- Map application outcomes to appropriate HTTP responses.

The API should not contain fingerprinting or similarity algorithm logic.

### 3.2 Core / Application

A proposed project boundary for application workflows and algorithm contracts.

The `JsonSchemaSimilarity.Core` library now exists and contains the provisional
algorithm contracts and the fake implementations. It does not yet contain an
application workflow layer that coordinates use cases; that remains proposed.

Responsibilities:

- Coordinate application use cases. (Proposed; not yet implemented.)
- Define the contracts required for fingerprinting and similarity operations.
  (Implemented.)
- Define application-level inputs, outputs, and error outcomes where appropriate.
  (Implemented for the current operations.)
- Avoid depending on ASP.NET Core-specific HTTP types. (Implemented; the Core
  library has no HTTP dependencies.)

Whether all these responsibilities belong in one project or need further
separation will be revisited when implementation requirements justify it.

### 3.3 Algorithm Implementations

Initial implementations are fake and clearly identified as such.
`FakeFingerprinter`, `FakeFingerprintValue`, and `FakeSimilarityComparer` are
implemented in the `JsonSchemaSimilarity.Core` library.

They provide deterministic, controlled outcomes for testing application
workflows. They must not be presented as real similarity research or as
evidence of algorithmic correctness.

A future API composition root is expected to select implementations through
dependency injection or an equivalent mechanism. No composition root exists yet.

The final location and packaging of real research implementations remain open.

## 4. Proposed Dependency Direction

```mermaid
flowchart TD
    Client[HTTP Client] --> API[ASP.NET Core API]
    API --> APP[Core / Application Workflows]
    APP --> FP[IFingerprinter Contract]
    APP --> SIM[ISimilarityComparer Contract]
    FP -. implemented by .-> FakeFP[Fake Fingerprinter Implementation]
    SIM -. implemented by .-> FakeSIM[Fake Similarity Comparer Implementation]
    API -. registers implementations .-> FakeFP
    API -. registers implementations .-> FakeSIM
```

The application workflow depends on contracts rather than concrete algorithm
implementations.

Only the contracts and the fake implementations exist today. The API, the
application workflow layer, and the dependency-injection composition shown in
this diagram are proposed and have not been implemented. The diagram therefore
describes the intended dependency direction, not the current code.

## 5. Initial Algorithm Boundaries

### Fingerprinting

Conceptually, fingerprinting accepts one JSON Schema and produces a result
that can be consumed by subsequent application operations. It is expressed as
`fingerprint(schema) -> Fingerprint`.

The exact input type, the internal fingerprint representation, metadata, and
versioning requirements have not yet been finalized. The current fake
implementation accepts raw JSON text and produces a deterministic placeholder
token that may collide; it is not a final fingerprint design. The `Fingerprint`
contract exposes a stable textual `Representation` for external consumers so
that the API does not depend on a concrete fingerprint type.

### Similarity

Conceptually, similarity evaluates how similar two inputs are and produces a
result. It is expressed as `similarity(Fingerprint, Fingerprint) -> Percentage`.

Following the project direction, the operation accepts two fingerprints rather
than two original schemas, so the expensive fingerprinting work is done once per
schema and each comparison is cheap and independent of the size of the original
schemas.

The result is a provisional percentage score in the range 0 to 100 inclusive.
The current fake implementation returns the maximum score for equal fake tokens
and the minimum score otherwise; it does not perform semantic JSON Schema
comparison.

The scoring method, percentage semantics, and error model are not finalized.

## 6. JSON Schema Input Representation

The system must distinguish between receiving a schema, validating its JSON
syntax, and applying JSON Schema-specific validation.

These are different responsibilities:

- Empty or whitespace-only input is reported by the fingerprinting operation as
  `SchemaInputError.EmptyInput`.
- Invalid JSON syntax is the responsibility of the input boundary. When a future
  HTTP API accepts raw JSON text, it must reject malformed JSON before
  constructing a `JsonSchemaDocument`. The Core operations do not parse JSON.
- A syntactically valid JSON document that is not a valid JSON Schema is out of
  scope for the current operations. Successful JSON parsing must not be
  presented as JSON Schema validation.

The initial API input representation has not yet been selected. Options include
accepting a JSON value through a request DTO or accepting raw JSON text.

The current `JsonSchemaDocument` contract in the Core library carries raw JSON
text without parsing or validating it. This is a provisional placeholder for the
Core boundary; it does not decide the HTTP/API input representation, which
remains open.

No canonicalization, normalization, or semantic-equivalence behavior is assumed
at this stage.

The eventual representation must be reviewed against research requirements,
including whether exact source-text preservation is necessary.

## 7. Schema Identity and Storage

Schema identifiers, persistence, and retrieval behavior have not yet been
finalized.

The initial prototype should avoid introducing a database before the required
workflow and persistence needs are understood.

Any temporary in-memory behavior must be documented with its limitations and
must not be described as durable storage.

## 8. Testing Strategy

The initial foundation should support:

- Unit tests for application workflows and fake implementations.
- Tests for invalid inputs and expected error outcomes.
- API integration tests for the end-to-end request workflow.
- Verification that application workflows depend on contracts rather than
  specific fake implementations.

The `JsonSchemaSimilarity.Core.Tests` project covers the contracts and fake
implementations: deterministic fingerprint vectors, similarity score boundaries,
the distinction between success and failure, null and undefined-value guards,
the JSON-syntax boundary, and verification that consumers work through the
interfaces with implementations that are independent of the fakes. API
integration tests do not exist yet.

Passing tests for fake implementations demonstrate software workflow behavior,
not the correctness or scalability of the eventual research algorithms.

## 9. Explicitly Deferred Decisions

The following decisions remain open:

- Final fingerprinting algorithm and representation.
- Final similarity algorithm and scoring semantics.
- Supported JSON Schema dialects and features.
- Schema input representation and source-preservation requirements.
- Schema identity, persistence, and retrieval requirements.
- Final API endpoints and request/response contracts.
- Integration and packaging of research implementations.
- Concurrency, caching, and performance optimization.
- Performance targets and evaluation datasets.
- Publication and licensing arrangements.

These decisions should be revisited when research findings, workload requirements,
or reviewer feedback provide sufficient evidence.

## 10. Implementation Status

At the time of writing (after the pre-Day 4 contract realignment):

Implemented:

- The repository, documentation, and a .NET 10 solution
  (`JsonSchemaSimilarity.slnx`).
- The `JsonSchemaSimilarity.Core` library with provisional contracts
  (`IFingerprinter`, `ISimilarityComparer`, `Fingerprint` with `Representation`,
  `JsonSchemaDocument`, the result types, and the `SchemaInputError` and
  `SimilarityError` enums).
- Deterministic fake implementations (`FakeFingerprinter`,
  `FakeFingerprintValue`, `FakeSimilarityComparer`).
- The `JsonSchemaSimilarity.Core.Tests` test project. The solution builds with
  zero warnings and zero errors.

The pre-Day 4 realignment changed `ISimilarity` (comparing two schemas, returning
`Same`/`Different`) into `ISimilarityComparer` (comparing two fingerprints,
returning a numeric score). This reflects the project direction that fingerprinting
is done once per schema, so comparisons operate on fingerprints.

Not yet implemented (proposed):

- The ASP.NET Core API and its endpoints.
- The application workflow layer that coordinates use cases.
- A dependency-injection composition root.
- Persistence, storage, concurrency, caching, and any C++ research integration.
- Real research algorithms and their input/output representations.

This section must be updated as implementation progresses. Proposed designs
must not be described as implemented until the corresponding code exists and
has been verified.
