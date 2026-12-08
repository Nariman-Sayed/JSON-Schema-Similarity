# Adding an Algorithm

**Status:** Provisional. A practical guide for plugging a fingerprinting/similarity
algorithm into the existing application foundation.

## 1. What an "algorithm" is here

An algorithm is three things registered together under one name:

1. A **Fingerprint subtype** — a concrete record derived from the abstract
   `Fingerprint` type (Core, `Contracts/Fingerprint.cs`). It carries whatever
   internal state the algorithm needs and exposes a textual `Representation`
   for external consumers.
2. An **`IFingerprinter`** — turns a `JsonSchemaDocument` (raw schema text) into
   a `FingerprintResult`.
3. An **`ISimilarityComparer`** — turns two fingerprints into a
   `SimilarityResult`.

The pair (fingerprinter, comparer) is registered in the API's
`AlgorithmRegistry` (`src/JsonSchemaSimilarity.Api/Infrastructure/AlgorithmRegistry.cs`)
under one name. Requests select an algorithm with the optional `"algorithm"`
field in the request body; the name is matched case-insensitively, and a
missing, null, empty, or blank name resolves to the default algorithm (`"fake"`).

## 2. Step by step

1. **Add the Fingerprint subtype in Core.** Create a record deriving from
   `Fingerprint` and implement `Representation`. Keep experimental or
   operational metadata out of it (see the rules in section 4).
2. **Implement `IFingerprinter`.** Consume `JsonSchemaDocument.RawJson`, return
   `FingerprintResult.Success(...)` or `FingerprintResult.Failure(...)`. Empty
   or whitespace-only input must return `SchemaInputError.EmptyInput`.
3. **Implement `ISimilarityComparer`.** Accept only your own Fingerprint type;
   for any other `Fingerprint` subtype, return
   `SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints)`.
4. **Register the pair at startup.** In `Program.cs`, call
   `registry.Register(name, fingerprinter, comparer)` where the registry is
   built (see the snippet below). Registration is a startup-only operation:
   call `registry.Freeze()` after the last registration, and registering after
   that throws `InvalidOperationException`; registering a duplicate name throws.
5. **Add the contract-test subclasses.** Create two small classes in
   `tests/JsonSchemaSimilarity.Core.Tests/Contracts/` (about 10 lines each, see
   section 5) so your implementation runs the shared contract tests.
6. **Call the API.** Send the optional `"algorithm": "<name>"` field to
   `POST /api/similarity/fingerprint` or `POST /api/similarity/compare`
   (see docs/api.md for the request and response shapes).

## 3. Code skeleton

The following is an **illustrative skeleton only**. It contains no real
algorithm logic and is not an implemented or selected research approach; it
shows the shape of the three pieces and how they fit together.

```csharp
// Core: the fingerprint value (src/JsonSchemaSimilarity.Core/...)
public sealed record SampleFingerprint(/* your internal state */) : Fingerprint
{
    public override string Representation => /* stable textual form of the state */;
}

// Core: schema text -> fingerprint
public sealed class SampleFingerprinter : IFingerprinter
{
    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        if (string.IsNullOrWhiteSpace(schema.RawJson))
        {
            return FingerprintResult.Failure(SchemaInputError.EmptyInput);
        }

        // Real logic goes here; keep it deterministic (fixed seed, see section 4).
        return FingerprintResult.Success(new SampleFingerprint(/* ... */));
    }
}

// Core: fingerprint x fingerprint -> score
public sealed class SampleSimilarityComparer : ISimilarityComparer
{
    public SimilarityResult Compare(Fingerprint left, Fingerprint right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left is not SampleFingerprint || right is not SampleFingerprint)
        {
            return SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints);
        }

        // Real logic goes here; the score must be within 0..100 inclusive.
        return SimilarityResult.Success(SimilarityResult.MinimumScore);
    }
}
```

Registration in `Program.cs` — shown as an example snippet only; the current
file registers `fake` (the default), `minhash`, and `compact`:

```csharp
builder.Services.AddSingleton<AlgorithmRegistry>(sp =>
{
    var registry = new AlgorithmRegistry(
        sp.GetRequiredService<IFingerprinter>(),
        sp.GetRequiredService<ISimilarityComparer>());

    // Startup-only registration. The name is what requests pass in the
    // "algorithm" field; matching is case-insensitive.
    registry.Register("sample", new SampleFingerprinter(), new SampleSimilarityComparer());

    registry.Freeze();
    return registry;
});
```

## 4. Rules

- **Determinism.** Fingerprinting the same input must produce the same output.
  If the algorithm uses randomness, derive it from a fixed seed; do not rely on
  process-level or environment-level state.
- **Score range.** A successful comparison returns a percentage from 0 to 100
  inclusive. `SimilarityResult.Success` enforces this and throws for out-of-range
  values, so clamp or normalise before calling it.
- **No experimental metadata in the contract types.** Do not place experimental
  metadata such as input size, timing, or other measurement data inside
  `Fingerprint` or `SimilarityResult`. The contracts carry the fingerprint value
  and the score; anything else is the algorithm's own concern, kept out of the
  shared types.
- **Large-input tests belong in Core tests.** The API enforces a 1 MiB request
  body limit at the server level, so the API is not the place to exercise large
  schema inputs. Put large-input tests in the Core test project, driving your
  `IFingerprinter`/`ISimilarityComparer` directly.
- **Registration at startup only.** Register algorithms where the composition
  root builds the `AlgorithmRegistry`. The registry is not designed for
  concurrent mutation, and nothing at request time should add or replace
  algorithms.

## 5. Contract-test subclasses

The shared contract tests live in
`tests/JsonSchemaSimilarity.Core.Tests/Contracts/`. Deriving two tiny classes
makes xUnit run them against your implementation:

```csharp
public sealed class SampleFingerprinterContractTests : FingerprinterContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new SampleFingerprinter();
}

public sealed class SampleSimilarityComparerContractTests : SimilarityComparerContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new SampleFingerprinter();

    protected override ISimilarityComparer CreateComparer() => new SampleSimilarityComparer();
}
```

The base classes assert only documented contract behaviour (blank-input
failure, non-empty representation, determinism, score range, and rejection of
foreign fingerprint types). Passing them is necessary, not sufficient: see
section 6.

## 6. Input, preprocessing, and what the tests do not tell you

- **Input is raw text.** The API hands your `IFingerprinter` the schema as raw
  text (`JsonSchemaDocument.RawJson`); it does not parse or validate JSON Schema
  semantics. If your algorithm needs a preprocessing step outside .NET (for
  example an external tool), it has to get its input from that raw text or from
  precomputed files. How such preprocessing is wired into the application is an
  open decision; this guide does not prescribe it.
- **The fake is a placeholder.** The default `"fake"` algorithm is a test double
  with no scientific meaning. Likewise, passing the contract tests says nothing
  about the quality of your similarity results — the tests check the software
  contract, not whether the scores measure JSON Schema similarity. That is a
  research question, validated separately.
- **The MinHash example.** The repository registers `"minhash"` as a worked
  example of the plug-in path described in this guide. Being registered does not
  mean that MinHash was selected as the project's algorithm.
- **The compact implementation.** The repository registers `"compact"`, a C#
  port of the `compact-bbit-minhash-v1` specification in
  `docs/research/fingerprint-candidates/COMPACT_FINGERPRINT_SPEC.md`. It runs the
  optional compact and exactness contract tests, and
  `tests/JsonSchemaSimilarity.Core.Tests/CompactGoldenVectorTests.cs` checks it
  against the Python reference vectors. Being registered does not mean that this
  algorithm was selected or that its scores are validated as a measure of JSON
  Schema similarity.

## 7. Optional contract tests for compact representations and exactness

Two optional contract test classes live next to the shared contract tests in
`tests/JsonSchemaSimilarity.Core.Tests/Contracts/`. The base contracts do not
require what they assert; an algorithm owner adds a sealed subclass for each
one, following the pattern in section 5, only when the implementation should
meet the stricter expectation.

- `CompactFingerprintContractTests` fingerprints a corpus of schemas
  (`{"type":"object"}`, `{}`, a schema with 300 properties, a deeply nested
  schema, and a schema with non-ASCII property names) and asserts that every
  fingerprint representation stays within 100 characters, counting the whole
  string. Add a subclass when external consumers should be able to display or
  store the representation without truncation.
- `ExactnessContractTests` checks two score properties: the same text
  fingerprinted twice scores 100, and two schemas that differ only in one
  constraint value (`"minimum": 0` versus `18`, `"maxLength": 10` versus `20`)
  score strictly below 100. Add a subclass when scores should react to a single
  changed constraint value. The fake pair passes because the fake fingerprint
  checksums the exact text; it does not compare JSON Schema.

`ContractViolationDetectionTests` shows that both classes catch violations: it
runs the contract test methods against a fingerprinter that returns a 150
character representation and a comparer that returns 100 for everything, and
asserts that they fail.

The MinHash worked example does not meet the 100 character rule today, so it
has no subclass for `CompactFingerprintContractTests`. Its pending expectations
are recorded as skipped facts in `PendingAlgorithmExpectations`, each with the
reason for skipping and the result of a throwaway run.

The compact implementation has subclasses for both optional classes in
`CompactAlgorithmContractTests`: `CompactCompactFingerprintContractTests` and
`CompactExactnessContractTests`. The doubled name is deliberate, because the
algorithm and the optional compact-representation contract share the word
"compact".

