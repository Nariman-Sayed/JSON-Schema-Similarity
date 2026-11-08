# Fingerprint Store Design Proposal

**Status:** Partially implemented - see Implementation status

**Last updated:** 2026-11-02

## 1. Problem and Scope

### 1.1 How to read this document

- **FACT** — Statements marked **FACT** were verified against the repository at the time of writing and cite a file path with a document heading or a code type/member.
- **PROPOSAL** — Statements marked **PROPOSAL** are recommendations or design options. None of them is implemented, agreed, or approved by this document.
- **PROPOSAL** — Where a section presents options, the trade-offs are assessments, not measured results; no benchmark or performance claim is made.
- **FACT** statements describe the repository at commit `2130329`. Later changes
  (for example new endpoints, a metrics option, or a frozen algorithm registry)
  may make some of them, and their line numbers, out of date.

### 1.2 Problem

- **FACT** — `POST /api/similarity/compare` fingerprints both supplied schemas on every request (`src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`, `Compare`, lines 47-82; `docs/api.md`, "2.2 Compare two schemas", lines 79-80).
- **FACT** — `POST /api/similarity/fingerprint` computes a fingerprint and returns only its textual representation; the fingerprint is not retained after the response (`src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`, `Fingerprint`, lines 23-45; `src/JsonSchemaSimilarity.Api/Contracts/FingerprintSchemaResponse.cs`).
- **FACT** — No storage or persistence exists. Persistence is explicitly out of scope for the current API slice (`docs/api.md`, "1. Purpose and Scope", lines 23-25), schema identity and storage are not finalized (`docs/architecture.md`, "7. Schema Identity and Storage", lines 195-204), and storage remains an open decision (`engineering-roadmap.md`, "6. Open Decisions", lines 72-88; "7. Current Status", lines 90-107).
- **FACT** — Storing fingerprints does not reduce the number of comparisons. With N stored fingerprints there are still N(N-1)/2 pairs; reducing pairs requires candidate generation or indexing, which is separate work (`docs/api.md`, "6. Current Limitations", lines 197-200; `docs/contracts.md`, "3. Similarity Contract", lines 65-71; `docs/architecture.md`, "5. Initial Algorithm Boundaries", lines 147-153).
- **PROPOSAL** — Add a process-local fingerprint store so that a schema can be fingerprinted once, stored, and later compared by identifier. The store is storage and comparison only; it does not reduce the pairwise comparison count.
- **PROPOSAL** — Reuse the existing `IFingerprinter`, `ISimilarityComparer`, and `AlgorithmRegistry` contracts. Do not introduce a new algorithm abstraction, a database, or a candidate-generation component.

### 1.3 In Scope

- **PROPOSAL** — A store endpoint that fingerprints a schema once and returns an identifier for the stored entry.
- **PROPOSAL** — Retrieval, deletion, and listing of stored entries by identifier.
- **PROPOSAL** — A comparison operation that accepts two stored identifiers and compares the stored fingerprints without re-fingerprinting the schemas.
- **PROPOSAL** — Entry metadata: the fingerprint value, the algorithm name used to create it, and the creation time.
- **PROPOSAL** — An algorithm-compatibility guard so that fingerprints created by different algorithms cannot be compared.
- **PROPOSAL** — Bounded capacity and documented error responses consistent with the existing Problem Details style.
- **PROPOSAL** — A test plan and an enumeration seam for a future candidate source.

### 1.4 Out of Scope

- **PROPOSAL** — Candidate generation, indexing, LSH, clustering, prefix indexes, or any other comparison-reduction technique. Only an enumeration seam is described.
- **PROPOSAL** — Durable persistence, a database, a distributed cache, or storage shared between processes or hosts.
- **PROPOSAL** — Authentication, authorization, multi-tenancy, or per-user isolation.
- **PROPOSAL** — Selecting, versioning, or evaluating a research fingerprinting or similarity algorithm.
- **PROPOSAL** — Parsing, validating, or canonicalizing JSON Schema content. Schema text remains opaque, as it is today.
- **PROPOSAL** — Deduplicating schemas by content. Whether duplicate submissions should be merged is left as an open question.
- **PROPOSAL** — Changing the existing `POST /api/similarity/fingerprint` or `POST /api/similarity/compare` behaviour.

## 2. Current Behaviour

- **FACT** — The API maps two routes: `POST /api/similarity/fingerprint` and `POST /api/similarity/compare` (`src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`, `MapSimilarityEndpoints`, lines 15-21).
- **FACT** — The fingerprint endpoint rejects a missing or blank `schema` with `400 Bad Request` (`SimilarityEndpoints.cs`, `Fingerprint`, lines 25-30), resolves the requested algorithm through `AlgorithmRegistry` (lines 32-35), calls `IFingerprinter.Fingerprint(new JsonSchemaDocument(request.Schema))` (line 37), maps a Core input failure to `400 Bad Request` (lines 39-42), and returns `{ "representation": ... }` (line 44).
- **FACT** — The compare endpoint rejects a missing or blank `leftSchema` or `rightSchema` with `400 Bad Request` (`SimilarityEndpoints.cs`, `Compare`, lines 51-56), resolves the requested algorithm (line 58), fingerprints the left schema (line 63), fingerprints the right schema (line 69), calls `ISimilarityComparer.Compare` (line 75), and returns `{ "score": ... }` (line 81).
- **FACT** — The compare request carries only raw schema text and an optional algorithm name; there is no identifier-based comparison mode (`src/JsonSchemaSimilarity.Api/Contracts/CompareSchemasRequest.cs`; `docs/api.md`, "2.2 Compare two schemas", lines 60-77).
- **FACT** — The fingerprint response exposes only the fingerprint's textual representation, not the fingerprint object (`src/JsonSchemaSimilarity.Api/Contracts/FingerprintSchemaResponse.cs`; `docs/api.md`, "2.1 Fingerprint a schema", lines 46-58).
- **FACT** — `AlgorithmRegistry` maps a case-insensitive algorithm name to an `IFingerprinter` and `ISimilarityComparer` pair; the default name is `"fake"`, and a null, empty, or whitespace name resolves to the default (`src/JsonSchemaSimilarity.Api/Infrastructure/AlgorithmRegistry.cs`, `AlgorithmRegistry`, lines 11-90).
- **FACT** — `AlgorithmRegistry` is documented as a startup-time registry that is not designed for concurrent mutation at request time (`AlgorithmRegistry.cs`, class remarks, lines 5-10).
- **FACT** — The API composition root registers the fake fingerprinter and comparer as singletons, then registers `AlgorithmRegistry` as a singleton backed by those contracts (`src/JsonSchemaSimilarity.Api/Program.cs`, lines 28-39).
- **FACT** — Errors use Problem Details through `Results.Problem(title, detail, statusCode)` (`SimilarityEndpoints.cs`, `UnknownAlgorithm`, `InvalidRequest`, `FromSchemaInputError`, and `FromSimilarityError`, lines 84-113; `docs/api.md`, "3. Error Behavior", lines 97-120).
- **FACT** — `SimilarityError.IncompatibleFingerprints` currently maps to `422 Unprocessable Entity` with the title `"Incomparable fingerprints"` (`SimilarityEndpoints.cs`, `FromSimilarityError`, lines 103-113; `docs/api.md`, "3. Error Behavior", line 110).
- **FACT** — The only request-size limit configured in `Program.cs` is a 1 MiB maximum request body, enforced by Kestrel (`Program.cs`, lines 6-8 and 12; `docs/api.md`, "3. Error Behavior", lines 113 and 116-120).
- **FACT** — `Fingerprint` is an abstract record with an abstract `Representation` string; concrete fingerprints derive from it (`src/JsonSchemaSimilarity.Core/Contracts/Fingerprint.cs`, `Fingerprint`, lines 16-34; `src/JsonSchemaSimilarity.Core/Fakes/FakeFingerprintValue.cs`, `FakeFingerprintValue`, lines 15-19).
- **FACT** — The `Fingerprint` contract states that a fingerprint is opaque to application code, that the representation is informational, and that equality, grouping, and similarity must use the fingerprint value itself rather than its representation (`Fingerprint.cs`, `Fingerprint` remarks, lines 6-32).
- **FACT** — The Core library has no HTTP dependencies and no application workflow layer; endpoints currently orchestrate Core operations directly (`docs/architecture.md`, "3.2 Core / Application", lines 69-87; "4. Proposed Dependency Direction", lines 122-125).
- **FACT** — The fake comparer returns the maximum score for equal fake tokens and the minimum score otherwise; it does not perform semantic comparison (`src/JsonSchemaSimilarity.Core/Fakes/FakeSimilarityComparer.cs`, `Compare`, lines 27-42; `docs/contracts.md`, "4. Fake Implementations", lines 126-130).
- **FACT** — The fake fingerprinter derives a deterministic token from the raw text using a non-cryptographic checksum, so different schemas can collide (`src/JsonSchemaSimilarity.Core/Fakes/FakeFingerprinter.cs`, `Fingerprint`; `docs/contracts.md`, "4. Fake Implementations", lines 119-125).
- **FACT** — Schema text is not parsed or validated by Core; malformed JSON inside the schema text is treated as opaque input (`src/JsonSchemaSimilarity.Core/Contracts/JsonSchemaDocument.cs`, `JsonSchemaDocument` remarks; `docs/api.md`, "3. Error Behavior", lines 122-133).
- **FACT** — No canonicalization or normalization is assumed (`docs/architecture.md`, "6. JSON Schema Input Representation", lines 189-193).

## 3. Decisions

### 3.1 Endpoint Shape

**PROPOSAL — options considered:**

- **PROPOSAL — Option A: extend the existing compare request with optional identifiers.** Add `leftId`/`rightId` to `CompareSchemasRequest` and accept either two schemas or two identifiers. Trade-off: this creates two mutually exclusive request modes in one contract, complicates validation and error mapping, and changes the meaning of an endpoint that is already documented as schema-based (`docs/api.md`, "2.2 Compare two schemas", lines 60-80).
- **PROPOSAL — Option B: add a stored-fingerprint collection and a separate identifier comparison route.** Use `POST /api/similarity/fingerprints` to store, `GET`/`DELETE /api/similarity/fingerprints/{id}` to retrieve and remove, `GET /api/similarity/fingerprints` to list, and `POST /api/similarity/fingerprints/compare` to compare two stored identifiers. Trade-off: one more route group to document, but the existing schema-based endpoints remain untouched and each request has one unambiguous meaning.
- **PROPOSAL — Option C: a single batch endpoint that accepts a collection of schemas and returns all pairwise scores.** Trade-off: this moves toward batch and candidate work, which is explicitly separate (`docs/api.md`, "6. Current Limitations", lines 197-200), and makes the first slice much larger.

**PROPOSAL — recommendation: Option B.** Keep the existing singular fingerprint route as the stateless "compute once and return" operation, and add a plural `/fingerprints` collection for stored entries. Keep comparison by identifiers on its own route so the existing compare contract does not change.

**PROPOSAL — proposed routes (none implemented):**

| Method | Route | Purpose | Success response | Basis |
| --- | --- | --- | --- | --- |
| `POST` | `/api/similarity/fingerprints` | Fingerprint a schema once and store the result. | `201 Created` with `Location: /api/similarity/fingerprints/{id}` and the stored entry. | PROPOSAL |
| `GET` | `/api/similarity/fingerprints/{id}` | Retrieve one stored entry. | `200 OK` with id, algorithm, representation, and creation time. | PROPOSAL |
| `GET` | `/api/similarity/fingerprints` | List stored entries. | `200 OK` with an array of id, algorithm, and creation-time summaries. | PROPOSAL |
| `DELETE` | `/api/similarity/fingerprints/{id}` | Remove one stored entry. | `204 No Content`. | PROPOSAL |
| `POST` | `/api/similarity/fingerprints/compare` | Compare two stored fingerprints by id. | `200 OK` with `{ "score": ... }`. | PROPOSAL |

- **PROPOSAL** — Reuse `FingerprintSchemaRequest` as the request body for `POST /api/similarity/fingerprints`, because the inputs are the same: an optional algorithm name and a required non-empty schema. A separate request DTO can be introduced later if the stored-fingerprint request gains fields that the stateless request does not have.
- **PROPOSAL** — Add a `StoredFingerprintResponse(Guid Id, string Algorithm, string Representation, DateTimeOffset CreatedAt)` response for store, get, and the `Location` target.
- **PROPOSAL** — Add a `StoredFingerprintSummaryResponse(Guid Id, string Algorithm, DateTimeOffset CreatedAt)` response for listing, so a list response does not repeat every representation. A caller that needs the representation can retrieve the entry by id.
- **PROPOSAL** — Reuse `CompareSchemasResponse` for the identifier comparison response, because the result is the same score-only shape.
- **PROPOSAL** — Add a `CompareStoredFingerprintsRequest(Guid LeftId, Guid RightId)` request body for the identifier comparison route.
- **PROPOSAL** — Use a `{id:guid}` route constraint so that a path segment that is not a GUID cannot match the route. This makes a malformed identifier indistinguishable from an unknown identifier at the routing layer and yields `404 Not Found`, consistent with "Unknown route" in `docs/api.md`, "3. Error Behavior", line 111. The alternative is to bind the segment as a string and return `400 Bad Request`; see the open questions.
- **PROPOSAL** — Treat `Guid.Empty` as a missing identifier on the compare route and return `400 Bad Request`. A missing non-nullable `Guid` property in the JSON body deserializes to `Guid.Empty` rather than failing binding, so the endpoint must validate it explicitly.
- **PROPOSAL** — Do not add `PUT` or `PATCH`. Stored entries are immutable; a changed schema is a new entry. A wrong method on these routes receives the framework's default `405 Method Not Allowed`, consistent with `docs/api.md`, "3. Error Behavior", line 112.
- **PROPOSAL** — Do not expose the fingerprint object over HTTP. Responses expose only its `Representation`, matching the existing fingerprint response (`docs/api.md`, "2.1 Fingerprint a schema", lines 46-58).
- **PROPOSAL** — Example wire shapes, illustrative only and not implemented:

```json
POST /api/similarity/fingerprints
{ "schema": "{\"type\":\"object\"}", "algorithm": "fake" }

201 Created
Location: /api/similarity/fingerprints/3f1c2b4a-5d6e-4f70-8a91-0b2c3d4e5f60
{
  "id": "3f1c2b4a-5d6e-4f70-8a91-0b2c3d4e5f60",
  "algorithm": "fake",
  "representation": "fake-fnv1a:9abfc9b4",
  "createdAt": "2026-11-01T12:00:00+00:00"
}
```

```json
POST /api/similarity/fingerprints/compare
{ "leftId": "3f1c2b4a-5d6e-4f70-8a91-0b2c3d4e5f60", "rightId": "8a7b6c5d-4e3f-4a2b-9c1d-0e1f2a3b4c5d" }

200 OK
{ "score": 100 }
```

### 3.2 Identifier

**PROPOSAL — options considered:**

- **PROPOSAL — Option A: server-generated GUID.** The store creates an opaque identifier for every accepted entry. Trade-off: no commitment to a schema-identity rule, no hashing, and no collision handling beyond the negligible GUID collision case; the cost is that submitting the same schema twice creates two entries unless a separate deduplication rule is added.
- **PROPOSAL — Option B: content-derived identifier.** Derive the identifier from the algorithm name and the raw schema text, for example with a cryptographic hash. Trade-off: repeated submissions of the same text under the same algorithm resolve to the same entry, which is idempotent and avoids duplicate storage; the cost is that the identifier commits to a schema-identity rule before that rule is decided, and the identifier changes when the algorithm name or the raw text changes.
- **PROPOSAL — Option C: content-derived identifier for internal deduplication plus a server-generated public identifier.** Trade-off: this keeps the public identifier opaque while allowing deduplication, but it introduces two identifiers and more policy than the first slice needs.

**PROPOSAL — recommendation: Option A, a server-generated GUID.** Generate the identifier inside the store with `Guid.NewGuid()` when an entry is accepted. The identifier is opaque, unique for practical purposes, and independent of the unresolved schema-identity decision (`docs/architecture.md`, "7. Schema Identity and Storage", lines 195-204; `engineering-roadmap.md`, "6. Open Decisions", lines 72-88).

- **PROPOSAL** — `Guid.CreateVersion7()` is an acceptable alternative if chronological ordering of identifiers is useful, because .NET 10 provides it. The choice between version 4 and version 7 is not material to this proposal; either produces an opaque identifier.
- **PROPOSAL** — When the same schema is stored twice under the same algorithm, create two independent entries with two different identifiers. Do not merge, overwrite, or reject the second submission.
- **FACT** — The current fake fingerprinter is deterministic: the same text always yields the same token (`docs/contracts.md`, "4. Fake Implementations", lines 119-125), and the fake comparer returns `100` for equal tokens (`docs/contracts.md`, "4. Fake Implementations", lines 126-130).
- **PROPOSAL** — With the current fakes, two entries created from the same schema under the same algorithm therefore contain equal fingerprint values, and comparing their identifiers returns `100`. A real algorithm is not assumed to guarantee this property until research establishes it.
- **PROPOSAL** — Do not deduplicate by fingerprint representation. The fingerprint contract states that the representation is informational and that equality must use the fingerprint value, not its representation (`src/JsonSchemaSimilarity.Core/Contracts/Fingerprint.cs`, `Fingerprint` remarks, lines 30-32). The fake fingerprint is also lossy and can collide (`docs/contracts.md`, "4. Fake Implementations", lines 119-125), so a representation-based key would merge distinct schemas.
- **PROPOSAL** — A content-derived identifier is not recommended for this slice because there is no canonicalization: whitespace or property-order differences in the raw text would produce different identifiers even when the schemas are semantically similar, and no canonicalization is assumed today (`docs/architecture.md`, "6. JSON Schema Input Representation", lines 189-193).
- **PROPOSAL** — If a content-derived identifier is chosen later, the algorithm name must be part of the derivation so that the same text stored under two algorithms does not collide, and a collision or mismatch must be handled explicitly rather than silently overwriting an entry.
- **PROPOSAL** — If deduplication is wanted later without changing the public identifier, add an internal content key and look it up before inserting. That is a future change and is not part of this proposal.

### 3.3 What an Entry Stores

- **PROPOSAL** — An entry stores the fingerprint value itself, the algorithm name used to create it, and the creation time. The identifier is assigned by the store.

**PROPOSAL — options considered:**

- **PROPOSAL — Option A: store the fingerprint value, algorithm name, and creation time (recommended).** Trade-off: comparison uses the value the contract requires, and the metadata is sufficient to enforce algorithm compatibility; the entry does not retain the original schema text.
- **PROPOSAL — Option B: store only the textual representation and algorithm name.** Trade-off: simpler to serialize, but comparison would rely on the representation, which the contract describes as informational and which may be lossy (`src/JsonSchemaSimilarity.Core/Contracts/Fingerprint.cs`, `Fingerprint` remarks, lines 30-32).
- **PROPOSAL — Option C: store the fingerprint value, algorithm name, creation time, and an algorithm version.** Trade-off: safer if an algorithm can change under the same name, but the registry has no version concept today (`src/JsonSchemaSimilarity.Api/Infrastructure/AlgorithmRegistry.cs`, `AlgorithmRegistry`), and cross-version comparability is undecided (`docs/contracts.md`, "2. Fingerprinting Contract", lines 37-45).
- **PROPOSAL — Option D: also store the original schema text.** Trade-off: useful for export, debugging, or audit, but increases memory use and retains input that comparison does not need; whether it is required is an open question.

**PROPOSAL — recommendation: Option A.** The remaining bullets in this section describe that option.

| Field | Type | Purpose | Basis |
| --- | --- | --- | --- |
| `Id` | `Guid` | Opaque identifier used by retrieval, deletion, and comparison. | PROPOSAL |
| `Fingerprint` | `Fingerprint` | The opaque value passed to `ISimilarityComparer.Compare`; not the textual representation. | PROPOSAL |
| `Algorithm` | `string` | The algorithm name that produced the fingerprint, used for compatibility checks. | PROPOSAL |
| `CreatedAt` | `DateTimeOffset` | UTC creation time for diagnostics and listing. | PROPOSAL |

- **FACT** — The contract states that equality, grouping, and similarity must use the fingerprint value itself rather than its representation (`src/JsonSchemaSimilarity.Core/Contracts/Fingerprint.cs`, `Fingerprint` remarks, lines 30-32), and `ISimilarityComparer.Compare` accepts `Fingerprint` values (`src/JsonSchemaSimilarity.Core/Contracts/ISimilarityComparer.cs`, `Compare`).
- **PROPOSAL** — Therefore the store keeps the `Fingerprint` value, not only its `Representation`, so that comparison uses the value required by the contract.
- **FACT** — The algorithm name is the key that `AlgorithmRegistry` uses to resolve the fingerprinter/comparer pair; the default name is `"fake"` and matching is case-insensitive (`src/JsonSchemaSimilarity.Api/Infrastructure/AlgorithmRegistry.cs`, `AlgorithmRegistry`, lines 14-17 and 70-90).
- **PROPOSAL** — Store the algorithm name as supplied by the request after defaulting a missing name to `AlgorithmRegistry.DefaultName`. Compare algorithm identity with `StringComparer.OrdinalIgnoreCase`, matching the registry's case-insensitive lookup, so that `"fake"` and `"FAKE"` are treated as the same algorithm.
- **PROPOSAL** — Do not add an algorithm version field in this slice. The current registry has no version concept (`AlgorithmRegistry.cs`, `AlgorithmRegistry`), and whether fingerprints are comparable across versions is explicitly undecided (`docs/contracts.md`, "2. Fingerprinting Contract", lines 37-45). A version field is an open question.
- **PROPOSAL** — Set `CreatedAt` with `DateTimeOffset.UtcNow` when the entry is accepted and serialize it as an ISO 8601 timestamp. The current API contracts do not define a timestamp convention, so this is a new convention.
- **PROPOSAL** — Do not store the original schema text. Comparison needs only the fingerprint, and retaining the text would increase memory use and retain input that is not needed for this feature. Whether export or debugging requires the text is an open question.
- **PROPOSAL** — Treat entries as immutable. Retrieval returns the stored entry; there is no update operation.

**PROPOSAL — status-code options for an algorithm mismatch:**

- **PROPOSAL — Option A: `422 Unprocessable Entity` (recommended).** Trade-off: matches the existing incomparable-fingerprints mapping, and the request is well formed but cannot be processed.
- **PROPOSAL — Option B: `409 Conflict`.** Trade-off: communicates a conflict between two stored states, but the project already uses `422` for this class of failure, so `409` would add a second convention.
- **PROPOSAL — Option C: `400 Bad Request`.** Trade-off: simple, but it suggests a malformed request rather than a valid request whose stored data is incompatible.

**PROPOSAL — algorithm-compatibility rule for comparison:**

- **PROPOSAL** — The identifier comparison operation must reject two entries whose stored algorithm names are not equal under `StringComparer.OrdinalIgnoreCase`.
- **PROPOSAL** — Return `422 Unprocessable Entity` for this case, with Problem Details title `"Incompatible fingerprints"` and detail `"Fingerprint '<leftId>' was created with algorithm '<left>' and fingerprint '<rightId>' with algorithm '<right>'. Stored fingerprints can only be compared when both were created by the same algorithm."`
- **FACT** — `422 Unprocessable Entity` is already the established status for incomparable fingerprints (`src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`, `FromSimilarityError`, lines 103-113; `docs/api.md`, "3. Error Behavior", line 110).
- **PROPOSAL** — Reusing `422` here keeps the error model consistent with the existing incomparable-fingerprints response.
- **PROPOSAL** — Do not fall back to re-fingerprinting a schema or to comparing representations when the algorithms differ. Rejecting the request is explicit and preserves the contract that a comparer is paired with its fingerprinter.
- **PROPOSAL** — Check in this order: request shape (`400`), left identifier exists (`404`), right identifier exists (`404`), algorithms match (`422`), the algorithm is still resolvable (`422`), then compare and map any `SimilarityError` with the existing mapping.
- **PROPOSAL** — If an entry's algorithm name is no longer present in `AlgorithmRegistry`, return `422 Unprocessable Entity` with title `"Incomparable fingerprints"` and a detail explaining that the stored algorithm is not registered. This is an edge case because the registry is startup-time and the store is process-local (`AlgorithmRegistry.cs`, class remarks, lines 5-10), but the response should not be a `500`.

### 3.4 Store Abstraction and Lifetime

- **FACT** — The Core library contains application-facing contracts and has no ASP.NET Core dependencies (`docs/architecture.md`, "3.2 Core / Application", lines 69-87).
- **FACT** — `Program.cs` is the composition root that registers contracts with their implementations (`docs/architecture.md`, "3.3 Algorithm Implementations", lines 98-101; `src/JsonSchemaSimilarity.Api/Program.cs`, lines 28-39).

**PROPOSAL — options considered for the interface location:**

- **PROPOSAL — Option A: interface and `FingerprintEntry` in Core, in-memory implementation in API infrastructure (recommended).** Trade-off: Core stays HTTP-free and defines the port, while the temporary implementation stays with the composition root and is tested from the API test project.
- **PROPOSAL — Option B: interface and implementation both in Core.** Trade-off: the implementation is testable from Core tests and reusable outside the API, but Core then contains a concrete storage policy rather than only contracts and algorithm abstractions.
- **PROPOSAL — Option C: interface and implementation both in the API project.** Trade-off: everything stays local to the host, but the store is no longer an application-facing contract and Core consumers cannot depend on it.

**PROPOSAL — options considered for thread safety:**

- **PROPOSAL — Option A: one `lock` around a `Dictionary<Guid, FingerprintEntry>` (recommended).** Trade-off: simplest to reason about, and the capacity check and byte accounting are atomic with the insert; contention is not a concern for this temporary store.
- **PROPOSAL — Option B: `ConcurrentDictionary` with a separate lock or an `Interlocked` counter for capacity.** Trade-off: better concurrent read throughput, but capacity and byte checks still need coordination and the implementation is harder to verify.
- **PROPOSAL — Option C: no synchronization.** Trade-off: not acceptable, because the store is a singleton serving concurrent requests.

**PROPOSAL — recommendation: Option A for both choices.** The remaining bullets in this section describe that combination.

- **PROPOSAL** — Define the store port in `src/JsonSchemaSimilarity.Core/Contracts/` as `IFingerprintStore`, together with a `FingerprintEntry` record. The port is an application-facing contract, and placing it in Core keeps it independent of HTTP, matching the existing contract layout (`docs/architecture.md`, "3.2 Core / Application", lines 69-87).
- **PROPOSAL** — Keep the interface deliberately small:

| Member | Purpose | Basis |
| --- | --- | --- |
| `bool TryAdd(Fingerprint fingerprint, string algorithm, out FingerprintEntry entry)` | Add an entry; return `false` when the store is full. The store assigns the id and creation time. | PROPOSAL |
| `bool TryGet(Guid id, out FingerprintEntry entry)` | Retrieve an entry by id. | PROPOSAL |
| `bool Remove(Guid id)` | Remove an entry; return `false` when it does not exist. | PROPOSAL |
| `IReadOnlyList<FingerprintEntry> List()` | Return a snapshot of all entries for listing and for the future candidate-source seam. | PROPOSAL |

- **PROPOSAL** — Keep the interface synchronous. The in-memory implementation performs no I/O, and a synchronous interface is the smallest correct shape for this slice. A persistent implementation would probably need asynchronous methods, so this choice should be revisited if persistence becomes imminent.
- **PROPOSAL** — Place the in-memory implementation in `src/JsonSchemaSimilarity.Api/Infrastructure/` next to `AlgorithmRegistry` and the exception handler, as `InMemoryFingerprintStore`. It is a host and composition concern, while Core remains free of storage policy. An alternative is to place both the interface and the implementation in Core; see the open questions.
- **PROPOSAL** — Under Option A, every mutation and read takes the same lock, and `List()` returns a copy so callers cannot mutate the internal collection.
- **PROPOSAL** — Register the store as a singleton in `Program.cs`, for example `builder.Services.AddSingleton<IFingerprintStore, InMemoryFingerprintStore>();` or a factory overload that supplies the configured limits. A singleton is required so that entries survive across requests.
- **PROPOSAL** — Do not add a repository, unit-of-work, service layer, or mediator between the endpoints and the store. The endpoints can orchestrate the store, the fingerprinter, the comparer, and the registry directly, consistent with the current "endpoints contain orchestration only" approach (`src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`, class remarks, lines 7-12).
- **PROPOSAL** — Document the lifetime explicitly: the store lives for the lifetime of the process, is lost on restart, and is not durable storage. This follows the architecture rule that temporary in-memory behaviour must be documented with its limitations and must not be described as durable storage (`docs/architecture.md`, "7. Schema Identity and Storage", lines 199-204).
- **PROPOSAL** — Proposed dependency direction, illustrative only and not implemented:

```mermaid
flowchart LR
    Client[HTTP Client] --> API[ASP.NET Core API]
    API --> STORE[IFingerprintStore]
    API --> REG[AlgorithmRegistry]
    REG --> FP[IFingerprinter]
    REG --> CMP[ISimilarityComparer]
    STORE -. implemented by .-> MEM[InMemoryFingerprintStore]
    API -. registers .-> MEM
```

### 3.5 Serialization

- **FACT** — `Fingerprint` is an abstract record with an abstract `Representation` property (`src/JsonSchemaSimilarity.Core/Contracts/Fingerprint.cs`, `Fingerprint`, lines 16-34), and `FakeFingerprintValue` is a concrete derived record (`src/JsonSchemaSimilarity.Core/Fakes/FakeFingerprintValue.cs`, `FakeFingerprintValue`, lines 15-19).
- **FACT** — The existing HTTP responses expose only strings and numbers: `FingerprintSchemaResponse` carries a string (`src/JsonSchemaSimilarity.Api/Contracts/FingerprintSchemaResponse.cs`), and `CompareSchemasResponse` carries a decimal (`src/JsonSchemaSimilarity.Api/Contracts/CompareSchemasResponse.cs`).
- **PROPOSAL** — No polymorphic serialization of `Fingerprint` is needed for this slice. The store is in-process and keeps object references; responses expose the id, algorithm name, creation time, and `Representation` string, never the fingerprint object.
- **PROPOSAL** — Do not add `JsonPolymorphic` or `JsonDerivedType` attributes to Core types, and do not add a custom `Fingerprint` converter now. Either would commit the contracts to a wire format before the fingerprint representation is decided (`docs/contracts.md`, "2. Fingerprinting Contract", lines 37-45; `engineering-roadmap.md`, "6. Open Decisions", line 83).
- **PROPOSAL** — Polymorphic serialization becomes necessary if stored entries are persisted to disk or a database, exported or imported, cached across processes, or returned as structured fingerprints over HTTP. In those cases the serializer must know the concrete fingerprint type behind the abstract `Fingerprint` reference.
- **PROPOSAL** — The System.Text.Json options at that point are: (a) annotate the `Fingerprint` base type with `[JsonPolymorphic]` and each concrete type with `[JsonDerivedType(typeof(...), typeDiscriminator: "...")]`; (b) write a custom `JsonConverter<Fingerprint>` in the persistence layer that writes a discriminator and delegates to the concrete type; or (c) customize `JsonSerializerOptions.TypeInfoResolver` or use a source-generated `JsonSerializerContext` with polymorphic metadata, which is relevant for trimming and ahead-of-time compilation.
- **PROPOSAL** — Option (a) is the least code but couples Core to serializer attributes and requires updating the base type whenever a concrete fingerprint type is added. Option (b) keeps Core serializer-agnostic and is the better fit if persistence is implemented outside Core. Option (c) is a deployment concern rather than a data-model choice.
- **PROPOSAL** — Persisting only `Representation` plus the algorithm name and reconstructing the fingerprint by parsing the representation is not generally safe. The contract states that the representation is informational and that equality must use the fingerprint value itself (`src/JsonSchemaSimilarity.Core/Contracts/Fingerprint.cs`, `Fingerprint` remarks, lines 30-32), so a representation may be lossy or may not round-trip. It would be acceptable only if a specific algorithm explicitly guarantees a reversible representation.
- **PROPOSAL** — If polymorphic serialization is introduced, the type discriminator must be stable and versioned, and unknown discriminators must fail explicitly rather than being silently deserialized into a wrong type.
- **PROPOSAL** — No serialization change is implemented by this proposal.

### 3.6 Limits

- **FACT** — The API enforces a 1 MiB maximum request body through Kestrel (`src/JsonSchemaSimilarity.Api/Program.cs`, lines 6-8 and 12; `docs/api.md`, "3. Error Behavior", lines 113 and 116-120).
- **FACT** — The internal fingerprint representation and its size are undecided; a fingerprint may be a string, a structured value, a graph, or another representation (`docs/contracts.md`, "2. Fingerprinting Contract", lines 37-45; `docs/architecture.md`, "5. Initial Algorithm Boundaries", lines 135-140).
- **PROPOSAL** — Apply three independent limits: a maximum number of entries, a maximum total estimated bytes for all entries, and a maximum estimated bytes for a single entry.
- **PROPOSAL** — Starting values, configurable and explicitly arbitrary rather than measured: 1,000 entries, 64 MiB total estimated bytes, and 2 MiB per entry. These are placeholders for review, not benchmark results.
- **PROPOSAL** — Estimate an entry's size as the UTF-8 byte count of its `Representation`, plus the UTF-8 byte count of its algorithm name, plus a fixed per-entry overhead constant. This is an estimate of retained data, not a measurement of CLR heap usage; actual process memory will be higher and is not bounded by this limit.
- **PROPOSAL** — Reject a new entry when any limit would be exceeded, and do not evict existing entries. Eviction would silently invalidate identifiers that clients already hold and would make later comparisons non-reproducible; rejection is deterministic and leaves existing entries stable.
- **PROPOSAL** — Return `507 Insufficient Storage` with Problem Details title `"Fingerprint store full"` and a detail that names the exceeded limit. `507` describes a storage-capacity failure more precisely than `503 Service Unavailable` (which suggests a temporary outage) or `429 Too Many Requests` (which suggests rate limiting). See the open questions for the status-code choice.
- **PROPOSAL** — Perform the capacity check and the insert under the same lock so that two concurrent requests cannot both pass the check and exceed a limit.
- **PROPOSAL** — A rejected `TryAdd` must not create an identifier, consume capacity, or partially insert an entry.
- **PROPOSAL** — The 1 MiB request limit bounds one schema input; it does not bound the number of entries or the total stored fingerprint size. A schema below 1 MiB can still produce a fingerprint that exceeds the per-entry limit, and a small schema can be rejected because the store is full.
- **PROPOSAL** — The 1 MiB limit applies to request bodies, not to response bodies. A `GET` of a large stored representation, or a list response, is not constrained by that limit; the entry and total-size limits bound how large those responses can become.
- **PROPOSAL** — A full store must not affect retrieval, deletion, or comparison of existing entries. Deleting an entry frees its estimated bytes and its slot, allowing a later add to succeed.
- **PROPOSAL** — Do not add a time-to-live or background eviction in this slice. If eviction is wanted later, it must be a separate, explicit decision because it changes identifier lifetime.

### 3.7 Seam for a Future Candidate Source

- **FACT** — Candidate generation, indexing, and comparison reduction are explicitly out of scope and remain separate work (`docs/api.md`, "6. Current Limitations", lines 197-200; `docs/architecture.md`, "5. Initial Algorithm Boundaries", lines 147-153; `docs/contracts.md`, "3. Similarity Contract", lines 65-71; `engineering-roadmap.md`, "8. Proposed Additions", lines 126-133).
- **FACT** — With N stored fingerprints, exhaustive comparison is still N(N-1)/2 pairs (`docs/api.md`, "6. Current Limitations", lines 197-200).

**PROPOSAL — options considered for the seam:**

- **PROPOSAL — Option A: expose store enumeration and keep candidate logic outside the store (recommended).** Trade-off: a future candidate source can be added without changing storage, but the store must return enough data (identifiers and entries) for that source.
- **PROPOSAL — Option B: expose only the HTTP listing endpoint.** Trade-off: no new internal contract, but a future candidate source would be coupled to HTTP DTOs and would not have access to fingerprint values.
- **PROPOSAL — Option C: put candidate grouping inside the store.** Trade-off: convenient for one use case, but it mixes storage with candidate generation and violates the explicit scope boundary.

**PROPOSAL — recommendation: Option A.** The remaining bullets in this section describe that seam.

- **PROPOSAL** — Expose `IFingerprintStore.List()` as the seam. It returns a snapshot of stored entries, from which a future component can enumerate identifiers and metadata without changing the store's storage responsibilities.
- **PROPOSAL** — A future candidate source would be a separate contract, for example one that accepts a stored identifier and returns a set of candidate identifiers. The comparison workflow would then iterate candidate pairs; the store would remain storage-only and would not group, cluster, index, or score.
- **PROPOSAL** — Keep the identifier comparison endpoint pairwise. A future batch or candidate-driven operation should be a separate endpoint or orchestration component, not a change to the meaning of the pairwise comparison route.
- **PROPOSAL** — Do not design or name an indexing algorithm, a locality-sensitive hashing scheme, a prefix index, or a clustering method in this proposal. The seam is enumeration only.
- **PROPOSAL** — The HTTP listing endpoint is a convenience view over the same enumeration; it is not itself a candidate-generation mechanism. A future candidate source may use the store interface directly without exposing its candidate logic over HTTP.

### 3.8 Error Cases and Status Codes

- **FACT** — Existing errors are Problem Details produced with `Results.Problem(title, detail, statusCode)`, and unexpected `500` responses are sanitized so internal exception details are not exposed (`src/JsonSchemaSimilarity.Api/Endpoints/SimilarityEndpoints.cs`, lines 84-113; `src/JsonSchemaSimilarity.Api/Program.cs`, lines 14-26; `docs/api.md`, "3. Error Behavior", lines 97-120).

**PROPOSAL — proposed error mapping (none implemented):**

| Condition | Status | Problem Details title and detail | Basis |
| --- | --- | --- | --- |
| Store request has a missing or blank `schema` | `400 Bad Request` | Reuse the existing `"Missing schema"` or `"Invalid schema input"` wording. | PROPOSAL |
| Store request names an unknown `algorithm` | `400 Bad Request` | Reuse the existing `"Unknown algorithm"` wording and available-name list. | PROPOSAL |
| Store request body is malformed HTTP JSON | `400 Bad Request` | Existing framework/handler behaviour. | PROPOSAL |
| Store request body exceeds 1 MiB | `413 Payload Too Large` | Existing Kestrel behaviour. | PROPOSAL |
| Store is at its entry or byte limit | `507 Insufficient Storage` | `"Fingerprint store full"`; detail names the exceeded limit and suggests deleting entries. | PROPOSAL |
| `GET` an unknown id | `404 Not Found` | `"Fingerprint not found"`; detail includes the requested id. | PROPOSAL |
| `GET` a malformed id | `404 Not Found` | Route constraint does not match; framework `404` via status code pages. | PROPOSAL |
| `GET` the collection | `200 OK` | Array of summaries, possibly empty. | PROPOSAL |
| `DELETE` an existing id | `204 No Content` | No body. | PROPOSAL |
| `DELETE` an unknown id | `404 Not Found` | `"Fingerprint not found"`; detail includes the requested id. | PROPOSAL |
| Compare request has a missing id | `400 Bad Request` | `"Missing fingerprint id"`; detail says both ids are required. | PROPOSAL |
| Compare request names an unknown left or right id | `404 Not Found` | `"Fingerprint not found"`; detail identifies the missing side and id. | PROPOSAL |
| Compare request names ids from different algorithms | `422 Unprocessable Entity` | `"Incompatible fingerprints"`; detail names both ids and algorithms. | PROPOSAL |
| Compare request names an algorithm no longer registered | `422 Unprocessable Entity` | `"Incomparable fingerprints"`; detail explains the stored algorithm is unavailable. | PROPOSAL |
| Compare request uses the same id twice | `200 OK` | Allowed; the comparer decides the score. | PROPOSAL |
| Wrong method on a store route | `405 Method Not Allowed` | Existing framework behaviour with an `Allow` header. | PROPOSAL |
| Unexpected server error | `500 Internal Server Error` | Existing sanitized Problem Details. | PROPOSAL |

- **PROPOSAL** — Apply the existing `ProblemDetails` configuration and exception handler unchanged (`Program.cs`, lines 14-26). No new exception handler is needed for expected store outcomes because the store returns `bool` results and the endpoints map them.
- **PROPOSAL** — Use `404` rather than `400` for a well-formed but unknown identifier, and let a malformed identifier fall through to `404` via the route constraint. This keeps the rule simple: an identifier that does not resolve to a stored entry is not found.
- **PROPOSAL** — Use `422` rather than `409 Conflict` for different algorithms. `409` usually describes a conflict with the current state of a resource, while `422` is already the project's status for fingerprints that cannot be compared (`docs/api.md`, "3. Error Behavior", line 110).
- **PROPOSAL** — Use `507` rather than `503` or `429` for a full store, because the failure is a capacity limit rather than a temporary outage or a request-rate limit. This is a decision for review; see the open questions.

## 4. Test Plan

- **PROPOSAL** — The following test cases are proposed. No test code is written by this document. Store implementation tests would live in `tests/JsonSchemaSimilarity.Api.Tests` if the implementation is placed in the API project; contract-level tests with a test double would live in `tests/JsonSchemaSimilarity.Core.Tests`, consistent with the existing split (`docs/architecture.md`, "8. Testing Strategy", lines 216-228).

### 4.1 Store Unit Tests

- **PROPOSAL** — Adding an entry returns `true`, assigns a non-empty id, records the supplied algorithm, and records a UTC creation time.
- **PROPOSAL** — Retrieving an added id returns the same fingerprint value, algorithm, and creation time.
- **PROPOSAL** — Retrieving an unknown id returns `false` and does not throw.
- **PROPOSAL** — Removing an existing id returns `true`; a subsequent retrieval returns `false`; removing the same id again returns `false`.
- **PROPOSAL** — Listing an empty store returns an empty snapshot.
- **PROPOSAL** — Listing after several adds returns every entry exactly once.
- **PROPOSAL** — Mutating the list returned by `List()` does not change the store, or the returned type does not permit mutation.
- **PROPOSAL** — Adding the same fingerprint value twice creates two entries with different ids.
- **PROPOSAL** — The entry limit rejects the add that would exceed it and leaves the previous entries intact.
- **PROPOSAL** — Deleting an entry after the store is full allows a subsequent add to succeed.
- **PROPOSAL** — The total-byte limit rejects an add that would exceed it.
- **PROPOSAL** — The per-entry limit rejects a single oversized entry even when the total budget has room.
- **PROPOSAL** — A rejected add does not consume capacity and does not leave a partially stored entry.
- **PROPOSAL** — Concurrent adds from multiple tasks do not lose entries, and the entry limit is never exceeded.
- **PROPOSAL** — Concurrent reads during writes return either a complete entry or no entry, never a partially constructed one.
- **PROPOSAL** — Algorithm names are stored as supplied, and `"fake"`/`"FAKE"` are treated as the same algorithm by the compatibility check.

### 4.2 API Integration Tests: Create, Read, List, Delete

- **PROPOSAL** — `POST /api/similarity/fingerprints` with a non-empty schema returns `201 Created`, a `Location` header, and a body with id, algorithm, representation, and creation time.
- **PROPOSAL** — Omitting `algorithm` stores the entry under `"fake"`, matching the registry default.
- **PROPOSAL** — Supplying `algorithm` as `"FAKE"` resolves successfully and the entry is retrievable.
- **PROPOSAL** — Supplying an unknown `algorithm` returns `400 Bad Request` with the existing `"Unknown algorithm"` Problem Details.
- **PROPOSAL** — A blank schema returns `400 Bad Request` with the existing schema-input Problem Details.
- **PROPOSAL** — A malformed HTTP request body returns `400 Bad Request` with Problem Details.
- **PROPOSAL** — A request body above 1 MiB returns `413 Payload Too Large` when exercised against real Kestrel; this may remain a manual test, as the existing 1 MiB test does (`docs/api.md`, "3. Error Behavior", lines 116-120).
- **PROPOSAL** — Storing the same schema twice returns two different ids.
- **PROPOSAL** — `GET /api/similarity/fingerprints/{id}` for a stored id returns `200 OK` with the same representation and metadata.
- **PROPOSAL** — `GET /api/similarity/fingerprints/{id}` for an unknown but well-formed id returns `404 Not Found` with Problem Details.
- **PROPOSAL** — `GET /api/similarity/fingerprints/not-a-guid` returns `404 Not Found` because the route constraint does not match.
- **PROPOSAL** — `GET /api/similarity/fingerprints` returns `200 OK` and a summary for every stored entry, without requiring a representation.
- **PROPOSAL** — `GET /api/similarity/fingerprints` on an empty store returns `200 OK` with an empty array.
- **PROPOSAL** — `DELETE /api/similarity/fingerprints/{id}` for a stored id returns `204 No Content`; a subsequent `GET` returns `404`.
- **PROPOSAL** — `DELETE` on an unknown id returns `404 Not Found`.
- **PROPOSAL** — A full store returns `507 Insufficient Storage` with Problem Details for a new add, while `GET` and `DELETE` of existing entries still succeed.
- **PROPOSAL** — Entries created in one request are visible in a later request handled by the same host, proving the store is a singleton rather than request-scoped.

### 4.3 API Integration Tests: Compare by Identifier

- **PROPOSAL** — Storing two schemas and comparing their ids returns `200 OK` with the same score as the existing schema-based compare for those schemas.
- **PROPOSAL** — Comparing an id with itself returns `200 OK`; with the fake comparer the score is `100`.
- **PROPOSAL** — Comparing two ids created from the same schema under the same algorithm returns the same score as comparing the schema with itself.
- **PROPOSAL** — Comparing an unknown left id returns `404 Not Found` and names the missing left id.
- **PROPOSAL** — Comparing an unknown right id returns `404 Not Found` and names the missing right id.
- **PROPOSAL** — Comparing a known left id with an unknown right id returns `404` before any algorithm-compatibility check.
- **PROPOSAL** — Comparing ids created under different algorithms returns `422 Unprocessable Entity` with title `"Incompatible fingerprints"` and a detail naming both algorithms.
- **PROPOSAL** — The different-algorithm test registers a second algorithm through `AlgorithmRegistry.Register` with test doubles (`src/JsonSchemaSimilarity.Api/Infrastructure/AlgorithmRegistry.cs`, `Register`, lines 46-60).
- **PROPOSAL** — Compare by identifier does not invoke `IFingerprinter`; a counting or throwing fingerprinter test double proves the stored fingerprint is used.
- **PROPOSAL** — Compare by identifier uses the comparer paired with the stored algorithm, not a hard-coded comparer.
- **PROPOSAL** — A missing `leftId` or `rightId` returns `400 Bad Request` with Problem Details.
- **PROPOSAL** — A malformed id in the compare body returns `400 Bad Request` because body binding fails before the endpoint runs.
- **PROPOSAL** — Comparing entries after one of them is deleted returns `404 Not Found`.

### 4.4 Regression and Contract Tests

- **PROPOSAL** — The existing `POST /api/similarity/fingerprint` behaviour is unchanged: non-empty schema returns the representation, blank schema returns `400`, unknown algorithm returns `400`.
- **PROPOSAL** — The existing `POST /api/similarity/compare` behaviour is unchanged for schema-based requests, including the `422` incompatible-fingerprints path produced by a test double.
- **PROPOSAL** — The store response contains no fingerprint object, no internal state, and no schema text; only the documented fields are present.
- **PROPOSAL** — Problem Details responses use `application/problem+json` and do not expose stack traces or internal exception details.
- **PROPOSAL** — The store does not change the behaviour of unknown routes or wrong methods on the existing endpoints.
- **PROPOSAL** — The store is isolated between separate `WebApplicationFactory<Program>` hosts, so tests do not leak entries into one another.

## 5. Open Questions

**PROPOSAL — the questions below need a human or mentor decision. The recommendation after each question is not a decision.**

1. **Should duplicate schema submissions create separate entries or resolve to one entry?** Recommendation: create separate entries with server-generated GUIDs for this slice, and defer deduplication. A content-derived identifier or an internal deduplication key is a later decision.
2. **Which status code should a full store return?** Recommendation: `507 Insufficient Storage`. Alternatives are `503 Service Unavailable` and `429 Too Many Requests`; the choice affects client retry behaviour.
3. **What should the capacity limits be, and should they be configuration or constants?** Recommendation: configurable placeholders of 1,000 entries, 64 MiB total estimated bytes, and 2 MiB per entry, pending measurement and review.
4. **Should the store ever evict entries?** Recommendation: no eviction in this slice; reject new entries instead. A time-to-live or least-recently-used policy would need a separate decision because it changes identifier lifetime.
5. **Should the store interface live in Core or in the API project, and where should the in-memory implementation live?** Recommendation: interface and `FingerprintEntry` in `JsonSchemaSimilarity.Core/Contracts`, implementation in `JsonSchemaSimilarity.Api/Infrastructure`. The alternative is both in Core, which makes the implementation testable from Core tests but mixes storage policy into the contract library.
6. **Should the store interface be synchronous or asynchronous?** Recommendation: synchronous for an in-memory store. If durable persistence is expected soon, an asynchronous interface avoids a breaking change later.
7. **Should the algorithm name be stored as supplied or canonicalized to the registered name?** Recommendation: store it as supplied after defaulting, and compare case-insensitively. Canonicalization would require a small change to `AlgorithmRegistry` and is not necessary for correctness.
8. **Should algorithm identity include a version?** Recommendation: not in this slice. The registry has no version concept, and cross-version comparability is undecided. A version field will be needed if algorithms can change under the same name.
9. **Should `DELETE` on an unknown id return `404` or be idempotent with `204`?** Recommendation: `404`, for consistency with `GET` and to give the caller feedback. The server state is unchanged either way.
10. **Should a malformed identifier return `400` or `404`?** Recommendation: `404` via a `{id:guid}` route constraint, treating an identifier that cannot exist as not found. The alternative is manual parsing and `400 Bad Request`.
11. **Should the list endpoint return summaries or full entries, and does it need pagination?** Recommendation: summaries without representations, with a plain array. The entry limit bounds the list size; pagination can be added later if the limit grows.
12. **Should the original schema text be stored for export, debugging, or audit?** Recommendation: no, because comparison needs only the fingerprint and retaining text increases memory use. This may change if the mentor requires export or traceability.
13. **Is the store expected to be process-local only, or shared between API instances?** Recommendation: process-local for this slice. A shared store would require a different implementation, a different lifetime, and probably asynchronous methods.
14. **Should the identifier comparison endpoint accept an algorithm override?** Recommendation: no. The algorithm comes from the stored entries, and an override would create ambiguity about which comparer applies.
15. **Should a stored fingerprint be comparable after its algorithm is removed from the registry?** Recommendation: return `422` rather than `500`, but the registry is startup-time and this is expected to be rare in a process-local store.

## 6. Recommendation Summary

| Decision | Recommendation | Basis |
| --- | --- | --- |
| Endpoint shape | Add a plural `/api/similarity/fingerprints` collection plus `POST /api/similarity/fingerprints/compare`; leave the existing two endpoints unchanged. | PROPOSAL |
| Identifier | Server-generated GUID; duplicate submissions create separate entries. | PROPOSAL |
| Entry contents | Store the `Fingerprint` value, the algorithm name, and a UTC creation time; do not store schema text. | PROPOSAL |
| Algorithm compatibility | Reject identifiers created by different algorithms with `422 Unprocessable Entity` and title `"Incompatible fingerprints"`. | PROPOSAL |
| Store abstraction | `IFingerprintStore` and `FingerprintEntry` in Core; `InMemoryFingerprintStore` in API infrastructure; singleton with a lock. | PROPOSAL |
| Serialization | No polymorphic serialization now; add it only for persistence or export, using type discriminators or a custom converter. | PROPOSAL |
| Limits | 1,000 entries, 64 MiB total estimated bytes, 2 MiB per entry; reject rather than evict; `507` when full. | PROPOSAL |
| Candidate seam | Expose store enumeration only; no indexing, LSH, clustering, or comparison reduction. | PROPOSAL |
| Lifetime | Process-local and non-durable; lost on restart. | PROPOSAL |

## 7. Implementation status

**Status:** Partially implemented. The decisions below were taken without review
feedback.

Implemented:

- A process-local store in the API project: `IFingerprintStore`,
  `InMemoryFingerprintStore`, `FingerprintEntry`, and store result types under
  `src/JsonSchemaSimilarity.Api/Infrastructure/`.
- `POST /api/similarity/fingerprints`,
  `GET /api/similarity/fingerprints/{id:guid}`,
  `DELETE /api/similarity/fingerprints/{id:guid}`, and
  `POST /api/similarity/fingerprints/compare`.
- Configurable limits through `FingerprintStoreOptions`, with defaults of 1,000
  entries, 64 MiB total representation bytes, and 2 MiB per entry.
- Store unit tests, API integration tests, and endpoint documentation in
  `docs/api.md`.

Decisions and deviations from the proposal:

- The store interface and the in-memory implementation both live in the API
  project, not in Core. This follows the project decision that storage is a host
  concern for this slice.
- A full store returns `503 Service Unavailable` with Problem Details title
  `"Fingerprint store is full"`; the proposal recommended `507 Insufficient
  Storage`.
- There is no list endpoint in this slice. The store interface accordingly has no
  `List()` member, so the proposed enumeration seam for a future candidate source
  is not implemented yet.
- An entry above the per-entry limit returns `413 Payload Too Large` with title
  `"Fingerprint too large"`, rather than using the full-store status for every
  limit.
- Size accounting uses only the UTF-8 byte count of each representation. The
  proposal also counted the algorithm name and a fixed per-entry overhead; this
  implementation does not.
- The store response uses the field name `createdUtc` rather than the proposal's
  `createdAt`, matching the endpoint contract implemented in this slice.

Unchanged from the proposal:

- Server-generated GUID identifiers; duplicate submissions create separate
  entries.
- The entry stores the fingerprint value, the algorithm name as supplied after
  defaulting, the UTC creation time, and the representation size. Schema text is
  never stored.
- Algorithm names are compared case-insensitively. Different algorithms return
  `422 Unprocessable Entity` with a detail naming both entries and algorithms.
- A malformed identifier returns `404` through the `{id:guid}` route constraint;
  unknown identifiers and `DELETE` on an unknown identifier also return `404`.
- No eviction, no durable persistence, no deduplication, and no algorithm
  version field.
