using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Runs the base fingerprinter contract against the compact fingerprinter.
/// </summary>
public sealed class CompactFingerprinterContractTests : FingerprinterContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new CompactFingerprinter();
}

/// <summary>
/// Runs the base similarity contract against the compact comparer.
/// </summary>
public sealed class CompactSimilarityComparerContractTests : SimilarityComparerContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new CompactFingerprinter();

    protected override ISimilarityComparer CreateComparer() => new CompactSimilarityComparer();
}

/// <summary>
/// Runs the optional 100-character representation contract against the compact
/// fingerprinter. The compact layout is always exactly 100 characters.
/// </summary>
public sealed class CompactCompactFingerprintContractTests : CompactFingerprintContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new CompactFingerprinter();
}

/// <summary>
/// Runs the optional exactness contract against the compact fingerprinter and
/// comparer pair.
/// </summary>
public sealed class CompactExactnessContractTests : ExactnessContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new CompactFingerprinter();

    protected override ISimilarityComparer CreateComparer() => new CompactSimilarityComparer();
}
