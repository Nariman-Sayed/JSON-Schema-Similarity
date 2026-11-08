# JSON Schema Similarity

Software foundation for large-scale JSON Schema similarity analysis, designed to support interchangeable fingerprinting and similarity implementations.

## Project Overview

This project aims to explore and build a system for identifying duplicate and near-duplicate JSON Schemas at scale.

The initial use case involves a large collection of schemas, potentially thousands of schemas, where comparing every schema against every other schema may become computationally expensive.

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

Research will investigate suitable representations and approaches for identifying structural similarity between JSON Schemas. The software architecture will evolve as research findings and integration requirements become clearer. Early prototypes and evaluation material exist under [docs/research](docs/research); they do not constitute a decision about the algorithm.

## Research

Exploration reports are collected under [docs/research](docs/research):

- [blaze-canonicalization](docs/research/blaze-canonicalization)
- [dataset](docs/research/dataset)
- [fingerprint-candidates](docs/research/fingerprint-candidates)
- [schema-graph-experiments](docs/research/schema-graph-experiments)
- [similarity-investigation](docs/research/similarity-investigation)

The software foundation summary is in [docs/swe-foundation-summary.md](docs/swe-foundation-summary.md); the HTTP API is documented in [docs/api.md](docs/api.md). The guide for adding an algorithm is [docs/adding-an-algorithm.md](docs/adding-an-algorithm.md), [docs/design/fingerprint-store-proposal.md](docs/design/fingerprint-store-proposal.md) is a design proposal for a fingerprint store, and [docs/design/blaze-integration-options.md](docs/design/blaze-integration-options.md) records options, not a decision.

## Technology

- Backend: C# and ASP.NET Core (provisional).
- Research integration: To be determined based on the selected research implementations and integration requirements.
- Testing: xUnit.

## HTTP API

A minimal ASP.NET Core API (`src/JsonSchemaSimilarity.Api`) exposes the current
workflow over HTTP:

- `POST /api/similarity/fingerprint` — fingerprint one schema.
- `POST /api/similarity/compare` — compare two schemas.
- `GET /api/similarity/algorithms` — list the registered algorithms.
- `POST /api/similarity/fingerprints` — fingerprint a schema once and keep the fingerprint in an in-memory store.
- `GET /api/similarity/fingerprints/{id}` and `DELETE /api/similarity/fingerprints/{id}` — read or remove a stored fingerprint.
- `POST /api/similarity/fingerprints/compare` — compare two stored fingerprints by id.
- `GET /health` — health check.

Fingerprint and compare requests may include an optional `algorithm` field,
which defaults to `"fake"` and is matched case-insensitively. Algorithms are
registered by name at startup. `"fake"` is a placeholder, not a real similarity
algorithm, so its scores say nothing about JSON Schema similarity. `"minhash"` is registered as a worked example of plugging in a real implementation; it is not a selected algorithm and its results have not been evaluated here.

Requests may also set `includeMetrics=true` to include size and timing fields in
the response. These are single-call timings at the API boundary, not benchmarks
and not algorithm comparisons. See [docs/api.md](docs/api.md) for
request/response contracts, error behavior, and local run instructions.

The fingerprint store is process-local and not durable, keeps fingerprints only
(never schema text), and is bounded by placeholder limits that are not measured
values. See [docs/api.md](docs/api.md) for the store endpoints and limits.

## Experiment UI

The API also serves a small experiment UI from its own origin. Run
`dotnet run --project src/JsonSchemaSimilarity.Api` and open
http://localhost:5080/ (the `http` launch profile). The page lets you edit two
schemas, choose an algorithm, fingerprint each side, compare them, and optionally
show size and timing metrics. The metrics are single-call timings, not a
benchmark.

## Building and Testing

Run the following from the repository root:

```
dotnet build JsonSchemaSimilarity.slnx
dotnet test JsonSchemaSimilarity.slnx
```

To run the API locally:

```
dotnet run --project src/JsonSchemaSimilarity.Api
```

To run only the API integration tests:

```
dotnet test tests/JsonSchemaSimilarity.Api.Tests
```

## Run with Docker

Build the image from the repository root:

```
docker build -t jsonschema-similarity-api .
```

Run it, mapping host port 8080 to the container port:

```
docker run --rm -p 8080:8080 jsonschema-similarity-api
```

The .NET 10 ASP.NET runtime image sets `ASPNETCORE_HTTP_PORTS=8080`, so the API
listens on container port 8080, and the image runs as the non-root `app` user.
Call the health endpoint with:

```
curl -sS http://localhost:8080/health
```

This returns `Healthy`.

> Built and run locally with Docker Desktop on Windows: `GET /health` returns
> `Healthy`, the container listens on port 8080, and the image is configured to
> run as a non-root user. Not verified: building the image in CI or on other
> platforms.

## Continuous Integration

A GitHub Actions workflow (`.github/workflows/ci.yml`) restores, builds, and tests
the solution in Release on every push to `main` and on pull requests. Line endings
are normalized through `.gitattributes`: Markdown, C#, project, solution, JSON, and
YAML files are checked out with LF.

## Development Principles

- Separate application logic from algorithm implementations.
- Prefer simple, testable designs over premature optimization.
- Make scalability decisions based on workload requirements and measurements.
- Document unresolved questions and revisit decisions when new evidence becomes available.

## Project Status

Initial exploration phase. The software foundation is in progress and is developed independently of the research algorithm.

- Core library with provisional contracts and deterministic fake implementations (the fakes are placeholders, not real similarity).
- HTTP API (`src/JsonSchemaSimilarity.Api`) with named algorithm selection, algorithm listing, optional size/timing metrics, and a health endpoint. See [docs/api.md](docs/api.md).
- In-memory fingerprint store with endpoints to store, read, delete, and compare fingerprints by id. The store is process-local and not durable, keeps fingerprints only (never schema text), and is bounded by placeholder limits that are not measured values. See [docs/api.md](docs/api.md).
- Experiment UI served by the API for editing two schemas, choosing an algorithm, fingerprinting, comparing, and optionally showing single-call metrics.
- MinHash registered as a worked example of plugging in a real implementation; it is not a selected algorithm and its results have not been evaluated here.
- Contract tests and a guide for adding an algorithm: see [docs/adding-an-algorithm.md](docs/adding-an-algorithm.md).
- Research material under [docs/research](docs/research), including prototypes and evaluation material. No algorithm has been selected.

The fingerprint algorithm, the meaning of a similarity score, and the storage model remain open questions.

The repository is currently private while project organization, collaboration, and open-source publication plans are being clarified.
