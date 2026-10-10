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

**Goal:** Establish a working application before the research algorithms are finalized.

Planned work:

- Define the initial application structure.
- Define contracts for fingerprinting and similarity operations.
- Implement fake fingerprinting and similarity components.
- Expose the initial functionality through an API.
- Add automated tests for application workflows.
- Document assumptions and integration points.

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

The repository and initial project documentation have been created.

The initial architecture and algorithm contracts have been drafted as Day 2 documentation. No software foundation code has been implemented yet.

The next step is to establish the software foundation and coordinate the initial engineering and research tasks.
