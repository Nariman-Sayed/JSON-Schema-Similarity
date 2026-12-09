using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Runs the <see cref="ExactnessContractTests"/> against the Core fake
/// implementations. The fake pair satisfies both cases only because the fake
/// fingerprint checksums the exact text: changed text yields a different token
/// and scores the minimum. The fake performs no JSON Schema comparison.
/// </summary>
public sealed class FakeExactnessContractTests : ExactnessContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new FakeFingerprinter();

    protected override ISimilarityComparer CreateComparer() => new FakeSimilarityComparer();
}
