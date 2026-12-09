using JsonSchemaSimilarity.Core.Contracts;
using Xunit.Sdk;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Proves that the optional contract tests catch violations. Each fact calls
/// one contract test method directly against a deliberately non-conforming
/// double from TestDoubles.cs and asserts that the xUnit assertions fail.
/// </summary>
public class ContractViolationDetectionTests
{
    private const string AnySchema = """{"type":"object"}""";

    [Fact]
    public void CompactFingerprintContractTests_CatchRepresentationLongerThan100Characters()
    {
        var violatingTests = new WithBadLongFingerprinter();

        Assert.ThrowsAny<XunitException>(
            () => violatingTests.Fingerprint_CorpusSchemas_RepresentationIsAtMost100Characters(AnySchema));
    }

    [Fact]
    public void ExactnessContractTests_CatchComparerThatAlwaysReturns100()
    {
        var violatingTests = new WithAlwaysHundredComparer();

        Assert.ThrowsAny<XunitException>(
            () => violatingTests.Compare_SchemasDifferingInOneConstraintValue_ReturnsScoreBelowMaximum(
                ExactnessContractTests.MinimumZeroSchema,
                ExactnessContractTests.MinimumEighteenSchema));
    }

    /// <summary>
    /// Runs the compact contract tests against <see cref="BadLongFingerprinter"/>,
    /// which returns a 150 character representation. Private, so xUnit does not
    /// run the inherited failing tests as real test cases.
    /// </summary>
    private sealed class WithBadLongFingerprinter : CompactFingerprintContractTests
    {
        protected override IFingerprinter CreateFingerprinter() => new BadLongFingerprinter();
    }

    /// <summary>
    /// Runs the exactness contract tests against <see cref="AlwaysHundredComparer"/>,
    /// which returns 100 for everything. Private for the same reason.
    /// </summary>
    private sealed class WithAlwaysHundredComparer : ExactnessContractTests
    {
        protected override IFingerprinter CreateFingerprinter() => new StubFingerprinter();

        protected override ISimilarityComparer CreateComparer() => new AlwaysHundredComparer();
    }
}
