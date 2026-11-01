using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Runs the <see cref="SimilarityComparerContractTests"/> against the Core fake
/// implementations. This subclass is the pattern a new algorithm owner copies:
/// override the two factories, and the inherited contract tests run unchanged.
/// </summary>
public sealed class FakeSimilarityComparerContractTests : SimilarityComparerContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new FakeFingerprinter();

    protected override ISimilarityComparer CreateComparer() => new FakeSimilarityComparer();
}
