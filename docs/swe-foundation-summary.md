# Software Foundation Summary

I built the software foundation so that the fingerprint and similarity algorithms can be replaced later without touching the rest of the system, because the research is still ongoing. This document records what exists, what I learned, and what is still open. It proposes no algorithm and does not evaluate the research reports (see `docs/research/`). Decisions listed here are proposals from the SWE side, pending research results and mentor (Juan) review.

## 1. What we investigated

How to build a testable application around two replaceable operations: fingerprinting a schema and comparing two fingerprints. The design is described in [architecture.md](architecture.md) and [contracts.md](contracts.md).

## 2. What we tried

- **Contracts** (`src/JsonSchemaSimilarity.Core/Contracts/`): `IFingerprinter` turns a `JsonSchemaDocument` into a `FingerprintResult`; `ISimilarityComparer` compares two `Fingerprint` values and returns a `SimilarityResult` with a score from 0 to 100.
- **Fakes** (`src/JsonSchemaSimilarity.Core/Fakes/`): a deterministic fake fingerprinter, and a fake comparer that returns 100 for equal tokens and 0 otherwise. They are placeholders, not real similarity.
- **Minimal API** (`src/JsonSchemaSimilarity.Api/`): `POST /api/similarity/fingerprint` and `POST /api/similarity/compare`, with request DTOs and Problem Details errors. See [api.md](api.md).
- **Tests:** unit tests for Core and integration tests for the API using `WebApplicationFactory`.
- **CI:** a GitHub Actions workflow ([ci.yml](../.github/workflows/ci.yml)) that restores, builds, and tests on every pull request and on pushes to `main`.

## 3. Examples/experiments

- With the fakes, the documented sample requests return `{"representation":"fake-fnv1a:9abfc9b4"}` for fingerprint and `{"score":0}` for compare ([api.md](api.md)).
- Verified locally by running the commands: `dotnet build` succeeds with 0 warnings and 0 errors, and `dotnet test` passes 55 tests (Core 35, API 20). CI status: see GitHub Actions.

## 4. What we learned

- Fingerprinting each schema once lowers the cost of each comparison, but it does not reduce the number of pairs. Reducing pairs (candidate generation or indexing) is a separate problem that no contract covers yet.
- The in-memory test host and real Kestrel behave differently for request-size limits: the 1 MiB limit only shows up on real Kestrel.
- The schema text is treated as opaque. Only malformed JSON in the HTTP request body is rejected; syntax validation of the schema text is deferred.

## 5. What did not work

- The exception handler had a `413` branch that could never run: Kestrel rejects oversized bodies before the handler, and the in-memory test host does not enforce the limit. I removed it and verified the 1 MiB limit manually against real Kestrel, since automated tests cannot cover it.
- Creating a new test host for every test was slow, so each test class now shares one host.

## 6. Open questions

These depend on research results or measurements, so I have not decided them. Each is a proposal from the SWE side, pending mentor review.

| Question | What would settle it |
| --- | --- |
| Should `Fingerprint.Representation` stay a single text value, or become a structured payload? | The fingerprint approach chosen by research. |
| Should the score stay a number from 0 to 100, and what does it mean? | Evaluation against labeled schema pairs. |
| Should the schema text be validated as JSON (adding `SchemaInputError.InvalidJson`) or stay opaque? | A decision on where validation belongs. |
| What input does a real algorithm need: raw JSON or an intermediate representation? | The research implementation. |
| In which language is the algorithm implemented, and how is it integrated (for example a CLI)? | The chosen implementation and its requirements. |
| Do we need storage or caching, and candidate generation to avoid comparing all pairs? | Measurements on a real dataset. |

Questions for the mentor: should the schema text be validated at the HTTP boundary, and is a storage layer expected in the deliverable, or is in-memory handling enough?

## 7. Possible next steps

None of these are started or agreed yet; see "Proposed Additions" in [engineering-roadmap.md](../engineering-roadmap.md).

- A clearly labelled baseline implementation, separate from the selected research algorithm.
- A benchmark harness on public schemas, using a download script (check licenses).
- Batch processing and candidate generation.
- Short architecture decision records for the deferred decisions.
- A Dockerfile, structured logging, and a health endpoint.