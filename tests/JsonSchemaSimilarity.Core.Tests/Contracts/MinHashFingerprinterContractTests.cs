using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Runs the <see cref="FingerprinterContractTests"/> against the MinHash
/// fingerprinter registered as a worked example.
/// </summary>
public sealed class MinHashFingerprinterContractTests : FingerprinterContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new MinHashFingerprinter();
}
