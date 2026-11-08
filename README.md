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

## Research

Exploration reports are collected under [docs/research](docs/research):

- [blaze-canonicalization](docs/research/blaze-canonicalization)
- [fingerprint-candidates](docs/research/fingerprint-candidates)
- [schema-graph-experiments](docs/research/schema-graph-experiments)
- [similarity-investigation](docs/research/similarity-investigation)

The software foundation summary is in [docs/swe-foundation-summary.md](docs/swe-foundation-summary.md); the HTTP API is documented in [docs/api.md](docs/api.md).

## Technology

- Backend: C# and ASP.NET Core (provisional).
- Research integration: To be determined based on the selected research implementations and integration requirements.
- Testing: xUnit.

## HTTP API

A minimal ASP.NET Core API (`src/JsonSchemaSimilarity.Api`) exposes the current
workflow over HTTP through two endpoints:

- `POST /api/similarity/fingerprint` — fingerprint one schema.
- `POST /api/similarity/compare` — compare two schemas.

The endpoints delegate to the Core contracts and are currently backed by the fake
implementations. See [docs/api.md](docs/api.md) for request/response contracts,
error behavior, and local run instructions.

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
- Minimal HTTP API (`src/JsonSchemaSimilarity.Api`) backed by the fakes. See [docs/api.md](docs/api.md).
- Research reports: see [docs/research](docs/research).

The fingerprint algorithm, the meaning of a similarity score, and the storage model remain open questions.

The repository is currently private while project organization, collaboration, and open-source publication plans are being clarified.
