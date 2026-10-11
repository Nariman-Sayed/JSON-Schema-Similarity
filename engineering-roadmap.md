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

**Status:** In progress. The solution, contracts, fake implementations, and
initial automated tests exist; the API has not been built.

**Goal:** Establish a working application before the research algorithms are finalized.

Work:

- Define the initial application structure. (Done in Days 1-3.)
- Define contracts for fingerprinting and similarity operations. (Done in Days 2-3; provisional.)
- Implement fake fingerprinting and similarity components. (Done in Day 3.)
- Expose the initial functionality through an API. (Not started; planned for Day 4.)
- Add automated tests for application workflows. (Started in Day 3: 23 tests covering the contracts and fakes.)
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

These decisions will be revisited as research findings, project requirements, and mentor feedback become available.

## 7. Current Status

Phase 1 (software foundation) is in progress, and planning for the foundation is complete.

Completed:

- Day 1: Repository and initial project scope.
- Day 2: Initial architecture, contracts, and research integration documentation.
- Day 3: `JsonSchemaSimilarity.Core` with provisional contracts and deterministic fake fingerprinting and similarity implementations, plus the `JsonSchemaSimilarity.Core.Tests` test project. 23 tests pass, and the solution builds with zero warnings and errors.

The API, application workflow layer, persistence, and real research algorithms do not exist yet.

Next task:

- Day 4: build the first minimal API vertical slice that exercises the existing contracts through the fake implementations. No API code exists today.

### Day 4 Readiness

The existing contracts are sufficient to begin a minimal vertical slice: an HTTP endpoint can depend on `IFingerprint` and/or `ISimilarity` and branch on the success/failure result types without the final research algorithms.

Unresolved questions that affect the first slice (to be decided minimally and reversibly, not settled by research):

- Which operation the first endpoint exposes (fingerprinting one schema, or comparing two schemas). Starting with a single operation keeps the slice small.
- The HTTP input representation for a schema. The Core contract currently carries raw JSON text; the HTTP representation remains open.
- How `SchemaInputError` maps to HTTP status codes.
- How the opaque fingerprint is serialized in a response, if it is returned at all.
- Whether an application workflow layer is introduced in the Core library, and how the fake implementations are registered (no composition root exists yet).
- Whether similarity consumes schemas or fingerprints in the workflow. This remains a research-integration question and should not be locked in by the first slice.
