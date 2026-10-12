using System.Globalization;
using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests;

public class OperationResultTests
{
    [Fact]
    public void FingerprintResult_Success_CarriesFingerprintAndNoError()
    {
        FingerprintResult result = FingerprintResult.Success(new FakeFingerprintValue("opaque-token"));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Fingerprint);
        Assert.Null(result.Error);
    }

    [Fact]
    public void FingerprintResult_Failure_CarriesErrorAndNoFingerprint()
    {
        FingerprintResult result = FingerprintResult.Failure(SchemaInputError.EmptyInput);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Fingerprint);
        Assert.Equal(SchemaInputError.EmptyInput, result.Error);
    }

    [Fact]
    public void FingerprintResult_Success_WithNullFingerprint_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => FingerprintResult.Success(null!));
    }

    [Fact]
    public void FingerprintResult_Failure_WithUndefinedError_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FingerprintResult.Failure((SchemaInputError)999));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100")]
    [InlineData("50")]
    [InlineData("0.01")]
    [InlineData("99.99")]
    public void SimilarityResult_Success_WithinRange_CarriesScoreAndNoError(string rawScore)
    {
        decimal score = decimal.Parse(rawScore, CultureInfo.InvariantCulture);

        SimilarityResult result = SimilarityResult.Success(score);

        Assert.True(result.IsSuccess);
        Assert.Equal(score, result.Score);
        Assert.Null(result.Error);
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("100.01")]
    [InlineData("-1")]
    [InlineData("101")]
    public void SimilarityResult_Success_OutsideRange_Throws(string rawScore)
    {
        decimal score = decimal.Parse(rawScore, CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => SimilarityResult.Success(score));
    }

    [Fact]
    public void SimilarityResult_Failure_CarriesErrorAndNoScore()
    {
        SimilarityResult result = SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Score);
        Assert.Equal(SimilarityError.IncompatibleFingerprints, result.Error);
    }

    [Fact]
    public void SimilarityResult_Failure_WithUndefinedError_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SimilarityResult.Failure((SimilarityError)999));
    }

    [Fact]
    public void FakeOperations_AreUsableThroughTheirContracts()
    {
        IFingerprinter fingerprinter = new FakeFingerprinter();
        ISimilarityComparer comparer = new FakeSimilarityComparer();

        FingerprintResult left = fingerprinter.Fingerprint(new JsonSchemaDocument("""{"type":"object"}"""));
        FingerprintResult right = fingerprinter.Fingerprint(new JsonSchemaDocument("""{"type":"object"}"""));

        Assert.True(left.IsSuccess);
        Assert.True(right.IsSuccess);

        SimilarityResult result = comparer.Compare(left.Fingerprint!, right.Fingerprint!);

        Assert.True(result.IsSuccess);
        Assert.Equal(SimilarityResult.MaximumScore, result.Score);
    }

    [Fact]
    public void Consumer_WorksThroughContracts_WithIndependentImplementations()
    {
        // CompareSchemas depends only on the interfaces, so implementations that
        // do not use the Core fakes can be substituted without changing it.
        decimal? score = CompareSchemas(
            new StubFingerprinter(),
            new StubSimilarityComparer(),
            """{"type":"object"}""",
            """{"type":"object"}""");

        Assert.Equal(SimilarityResult.MaximumScore, score);
    }

    [Fact]
    public void Consumer_ReportsFailure_WhenFingerprintingFails()
    {
        // The consumer handles the failure result of the contract rather than
        // relying on an exception.
        decimal? score = CompareSchemas(
            new FakeFingerprinter(),
            new FakeSimilarityComparer(),
            string.Empty,
            """{"type":"object"}""");

        Assert.Null(score);
    }

    private static decimal? CompareSchemas(
        IFingerprinter fingerprinter,
        ISimilarityComparer comparer,
        string left,
        string right)
    {
        FingerprintResult leftResult = fingerprinter.Fingerprint(new JsonSchemaDocument(left));
        FingerprintResult rightResult = fingerprinter.Fingerprint(new JsonSchemaDocument(right));

        if (!leftResult.IsSuccess || !rightResult.IsSuccess)
        {
            return null;
        }

        SimilarityResult result = comparer.Compare(leftResult.Fingerprint!, rightResult.Fingerprint!);
        return result.IsSuccess ? result.Score : null;
    }
}
