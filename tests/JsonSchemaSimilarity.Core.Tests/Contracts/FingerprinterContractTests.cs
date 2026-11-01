using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Reusable contract tests for any <see cref="IFingerprinter"/> implementation.
/// </summary>
/// <remarks>
/// These tests assert only behaviour that the contracts document (see
/// docs/contracts.md and the XML documentation of the Core contract types):
/// empty or whitespace-only input fails with
/// <see cref="SchemaInputError.EmptyInput"/>, non-empty input succeeds with a
/// fingerprint whose textual representation is non-empty, and fingerprinting the
/// same input is deterministic.
///
/// Determinism is required of every implementation. An algorithm that uses
/// randomness must derive it from a fixed seed so that repeated runs on the same
/// input produce the same result.
///
/// Deliberately NOT asserted here: different inputs are allowed to collide on the
/// same fingerprint, so fingerprint inequality for different inputs is not a
/// contract. Null-argument behaviour, score semantics, and any mathematical
/// properties of the comparison are likewise outside these tests, because the
/// contract documents do not state them.
///
/// To test a new implementation, derive a small sealed subclass that overrides
/// <see cref="CreateFingerprinter"/>; xUnit runs the inherited tests against it.
/// </remarks>
public abstract class FingerprinterContractTests
{
    private const string SampleSchema = """{"type":"object","properties":{"id":{"type":"string"}}}""";

    /// <summary>Creates the fingerprinter under test.</summary>
    protected abstract IFingerprinter CreateFingerprinter();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Fingerprint_BlankInput_ReturnsEmptyInputFailure(string rawJson)
    {
        IFingerprinter fingerprinter = CreateFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(rawJson));

        Assert.False(result.IsSuccess);
        Assert.Null(result.Fingerprint);
        Assert.Equal(SchemaInputError.EmptyInput, result.Error);
    }

    [Theory]
    [InlineData("""{"type":"object"}""")]
    [InlineData(SampleSchema)]
    public void Fingerprint_NonEmptyInput_ReturnsSuccessWithNonEmptyRepresentation(string rawJson)
    {
        IFingerprinter fingerprinter = CreateFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(rawJson));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.NotNull(result.Fingerprint);
        Assert.False(string.IsNullOrEmpty(result.Fingerprint!.Representation));
    }

    [Fact]
    public void Fingerprint_SameInputFingerprintedTwice_ProducesEqualRepresentation()
    {
        // Determinism: the same input must yield the same fingerprint output.
        // An algorithm that uses randomness must fix its seed. This compares the
        // textual representations produced by two separate calls; it does not
        // make the representation an equality token for external consumers.
        IFingerprinter fingerprinter = CreateFingerprinter();

        FingerprintResult first = fingerprinter.Fingerprint(new JsonSchemaDocument(SampleSchema));
        FingerprintResult second = fingerprinter.Fingerprint(new JsonSchemaDocument(SampleSchema));

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.NotNull(first.Fingerprint);
        Assert.NotNull(second.Fingerprint);
        Assert.Equal(first.Fingerprint!.Representation, second.Fingerprint!.Representation);
    }
}
