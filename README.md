# JSON Schema Similarity

Software foundation for large-scale JSON Schema similarity analysis, designed to support interchangeable fingerprinting and similarity implementations.

## Project Overview

This project aims to explore and build a system for identifying duplicate and near-duplicate JSON Schemas at scale.

The initial use case involves a large collection of schemas, potentially exceeding 8,000 schemas, where comparing every schema against every other schema may become computationally expensive.

The project separates software engineering from algorithm research so that the system can be developed and tested while fingerprinting and similarity approaches are still being investigated.

## Current Scope

The initial software foundation will focus on:

- Defining conceptual contracts for fingerprinting and similarity operations.
- Providing fake implementations to validate the application workflow before research algorithms are available.
- Establishing an API and automated tests.
- Keeping research implementations replaceable without requiring unnecessary changes to the rest of the system.
- Documenting assumptions, design decisions, and integration requirements.

## Research Status

The fingerprinting and similarity algorithms have not yet been finalized.

Research will investigate suitable representations and approaches for identifying structural similarity between JSON Schemas. The software architecture will evolve as research findings and integration requirements become clearer.

## Technology

- Backend: C# and ASP.NET Core (provisional).
- Research integration: To be determined based on the selected research implementations and integration requirements.
- Testing: xUnit.

## Building and Testing

Run the following from the repository root:

```
dotnet build JsonSchemaSimilarity.slnx
dotnet test JsonSchemaSimilarity.slnx
```

## Development Principles

- Separate application logic from algorithm implementations.
- Prefer simple, testable designs over premature optimization.
- Make scalability decisions based on workload requirements and measurements.
- Document unresolved questions and revisit decisions when new evidence becomes available.

## Project Status

Phase 1 (software foundation) is in progress.

Completed:

- Day 1: repository and initial project scope.
- Day 2: initial architecture, algorithm contracts, and research integration documentation.
- Day 3: `JsonSchemaSimilarity.Core` with provisional contracts and deterministic fake fingerprinting and similarity implementations, plus an xUnit test project. The solution builds with zero warnings and errors.
- Pre-Day 4 contract realignment: `IFingerprinter` produces a `Fingerprint`, `ISimilarityComparer` compares two fingerprints and returns a provisional numeric similarity score, and the fingerprint contract exposes a stable textual representation for external consumers.

The contract realignment is a design decision of this project's foundation, not a finalized research result. The fingerprint algorithm, the meaning of a similarity score, and the storage model remain open questions.

No API, database, or persistence layer exists yet. The next task is Day 4: a minimal API vertical slice backed by the fake implementations.

The repository is currently private while project organization, collaboration, and open-source publication plans are being clarified.
