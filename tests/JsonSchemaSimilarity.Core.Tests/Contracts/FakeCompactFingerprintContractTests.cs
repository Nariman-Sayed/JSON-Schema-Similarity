using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Runs the <see cref="CompactFingerprintContractTests"/> against the Core fake
/// fingerprinter. This subclass is the pattern a new algorithm owner copies:
/// override the factory, and the inherited contract tests run unchanged.
/// </summary>
public sealed class FakeCompactFingerprintContractTests : CompactFingerprintContractTests
{
    protected override IFingerprinter CreateFingerprinter() => new FakeFingerprinter();
}
