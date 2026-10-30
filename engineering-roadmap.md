# Engineering Roadmap

## 1. Project Goal

Build a software system for identifying duplicate and near-duplicate JSON Schemas in large collections.

The software foundation will be developed independently of the fingerprinting and similarity research so that algorithm implementations can be integrated as research progresses.

## 2. Development Principles

- Separate application logic from fingerprinting and similarity algorithms.
- Start with simple, testable implementations.
- Keep research-dependent components replaceable.
- Avoid premature optimization and architectural complexity.
- Record assumptions and revisit decisions when evidence becomes available.

## 3. Phase 1 — Software Foundation

**Status:** In progress. The solution, provisional contracts, fake
implementations, automated tests (Core unit tests and API integration tests), a
minimal API vertical slice, and a continuous-integration workflow exist; the
application workflow layer, real research algorithms, and storage or persistence
have not been built.

**Goal:** Establish a working application before the research algorithms are finalized.

Work:

- Define the initial application structure. (Done across the Repository setup and scope, Architecture and contracts, and Core library with fake implementations milestones.)
- Define contracts for fingerprinting and similarity operations. (Done in the Architecture and contracts and Core library with fake implementations milestones; realigned in the Contract realignment so similarity compares fingerprints and returns a numeric score.)
- Implement fake fingerprinting and similarity components. (Done in the Core library with fake implementations milestone; updated in the Contract realignment to match the realigned contracts.)
- Expose the initial functionality through an API. (Done in the Minimal API milestone: `POST /api/similarity/fingerprint` and `POST /api/similarity/compare`.)
- Add automated tests for application workflows. (Done in the Core library with fake implementations milestone and the Contract realignment for contract boundaries, and in the Minimal API milestone for the API endpoints end-to-end.)
- Add continuous integration. (Done in the Design review and test hardening milestone: `.github/workflows/ci.yml` restores, builds, and tests the solution in Release on push to `main` and on pull requests.)
- Document assumptions and integration points. (Ongoing.)

**Expected outcome:** A working, testable application whose algorithm implementations can be replaced without redesigning the entire system.

## 4. Phase 2 — Research Integration

**Goal:** Integrate research findings into the existing software foundation.

Planned work:

- Evaluate candidate fingerprinting approaches.
- Evaluate candidate similarity approaches.
- Define the integration requirements for selected implementations.
- Replace fake implementations incrementally.
- Validate behavior using representative JSON Schema pairs and collections.

The final algorithms and their integration mechanisms remain open decisions until research provides sufficient evidence.

Exploration reports now exist under [docs/research](docs/research) (Blaze
canonicalization, fingerprint candidates, schema graph experiments, and
similarity investigation). They are exploration notes, not selected
implementations, and no conclusions are drawn from them here.

## 5. Phase 3 — Evaluation and Optimization

**Goal:** Evaluate the system against realistic workloads and improve it based on measured results.

Planned work:

- Define representative datasets and evaluation scenarios.
- Measure correctness, runtime, and resource usage.
- Identify performance bottlenecks.
- Evaluate scalability improvements based on observed needs.
- Document limitations and future improvements.

Concurrency, caching, and other optimization strategies will be considered when workload requirements and measurements justify them.

## 6. Open Decisions

The following decisions remain unresolved:

- Final fingerprinting algorithm.
- Final similarity algorithm and scoring method.
- JSON Schema dialects and supported features.
- Storage requirements and data management strategy.
- Integration mechanism for research implementations.
- Performance targets and evaluation criteria.
- Open-source publication and licensing arrangements.
- The shape of `Fingerprint.Representation` versus a structured fingerprint payload.
- JSON syntax validation of schema text and a possible `SchemaInputError.InvalidJson` value.
- C++ versus C# for research implementations and the integration mechanism (for example a CLI), pending research.
- Storage and caching strategy, pending measurements.

These decisions will be revisited as research findings, project requirements, and mentor feedback become available.

## 7. Current Status

Phase 1 (software foundation) is in progress, and planning for the foundation is complete.

Completed:

- Repository setup and scope: repository and initial project scope.
- Architecture and contracts: initial architecture, contracts, and research integration documentation.
- Core library with fake implementations: `JsonSchemaSimilarity.Core` with provisional contracts and deterministic fake fingerprinting and similarity implementations, plus the `JsonSchemaSimilarity.Core.Tests` test project. The solution builds with zero warnings and errors.
- Contract realignment: aligned the contracts with the project direction. `IFingerprinter.Fingerprint` produces a `Fingerprint`; `ISimilarityComparer.Compare` accepts two `Fingerprint`s and returns a `SimilarityResult` carrying a provisional percentage score in the range 0-100. The `Fingerprint` contract exposes a stable textual representation, and the error model was split into `SchemaInputError` (fingerprinting input) and `SimilarityError` (incompatible fingerprints).
- Minimal API: `JsonSchemaSimilarity.Api`, a minimal ASP.NET Core API with `POST /api/similarity/fingerprint` and `POST /api/similarity/compare`, backed by the fake implementations through dependency injection, plus the `JsonSchemaSimilarity.Api.Tests` integration test project. See `docs/api.md`.
- Design review and test hardening: removed a dead `413` branch from the API exception handler, shared one `WebApplicationFactory<Program>` host per API test class through `IClassFixture`, added a root `.gitattributes` for line-ending normalization, and added a GitHub Actions workflow (`.github/workflows/ci.yml`) that builds and tests the solution in Release.

The application workflow layer, persistence, and real research algorithms do not exist yet.

Next task:

- Phase 2 research integration (to be defined as research findings become available).

### Minimal API Outcome

The Minimal API milestone added the first API vertical slice: two endpoints that depend only on `IFingerprinter` and `ISimilarityComparer` and branch on the success/failure result types, backed by the fake implementations through dependency injection. The following were decided minimally and remain reversible, not settled by research:

- The fingerprinting endpoint returns the fingerprint's textual representation; the compare endpoint fingerprints both schemas and returns the numeric score.
- Each schema is carried as raw text; the API rejects malformed HTTP request JSON but treats the schema text as opaque, consistent with the Core boundary.
- Boundary validation and `SchemaInputError.EmptyInput` map to HTTP 400, and `SimilarityError.IncompatibleFingerprints` maps to HTTP 422, as Problem Details.
- A per-request body limit of 1 MiB is applied.

Still unresolved (unchanged by the Minimal API milestone):

- The final HTTP input representation for a schema.
- The final API endpoints and request/response contracts.
- Whether an application workflow layer is introduced in the Core library.
- How the opaque fingerprint is represented in a response beyond its provisional text.
- Candidate generation, indexing, or any comparison-reduction strategy.

## 8. Proposed Additions (Not Started; Pending Team Agreement and Mentor Review)

These are proposals only. They are not started, not agreed, and not approved. They are recorded here so they can be discussed and, if agreed, scheduled.

- A clearly labelled baseline implementation, distinct from the selected research algorithm. It would provide an end-to-end path through the real contracts without claiming to be the final fingerprint or similarity method.
- A benchmark harness over public schemas with a download script. SchemaStore is a temporary candidate source until the mentor's dataset is provided; licenses must be checked before any data is committed.
- Batch processing and candidate generation to reduce the number of pairwise comparisons.
- Architecture decision records (ADRs) for the provisional and deferred decisions.
- A `Dockerfile`, structured logging, and a health endpoint.
