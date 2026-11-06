using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Runs the <see cref="SimilarityComparerContractTests"/> against the MinHash
/// fingerprinter and comparer registered as a worked example.
/// </summary>
public sealed class MinHashSimilarityComparerContractTests : SimilarityComparerContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new MinHashFingerprinter();

    protected override ISimilarityComparer CreateComparer() => new MinHashSimilarityComparer();
}
