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
        FingerprintResult result = FingerprintResult.Failure(SchemaInputError.InvalidSchema);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Fingerprint);
        Assert.Equal(SchemaInputError.InvalidSchema, result.Error);
    }

    [Fact]
    public void SimilarityResult_Success_CarriesClassificationAndNoError()
    {
        SimilarityResult result = SimilarityResult.Success(SimilarityClassification.Same);

        Assert.True(result.IsSuccess);
        Assert.Equal(SimilarityClassification.Same, result.Classification);
        Assert.Null(result.Error);
    }

    [Fact]
    public void SimilarityResult_Failure_CarriesErrorAndNoClassification()
    {
        SimilarityResult result = SimilarityResult.Failure(SchemaInputError.InvalidSchema);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Classification);
        Assert.Equal(SchemaInputError.InvalidSchema, result.Error);
    }

    [Fact]
    public void Operations_AreUsableThroughTheirContracts()
    {
        // The workflow below depends only on the contract types, not on the fake
        // types, demonstrating that a research implementation can replace the fake.
        IFingerprint fingerprinter = new FakeFingerprint();
        ISimilarity similarity = new FakeSimilarity();
        var document = new JsonSchemaDocument("""{"type":"object"}""");

        FingerprintResult fingerprintResult = fingerprinter.Fingerprint(document);
        SimilarityResult similarityResult = similarity.Compare(document, document);

        Assert.True(fingerprintResult.IsSuccess);
        Assert.True(similarityResult.IsSuccess);
        Assert.Equal(SimilarityClassification.Same, similarityResult.Classification);
    }

    [Fact]
    public void SimilarityResult_Success_WithUnknownClassification_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SimilarityResult.Success(SimilarityClassification.Unknown));
    }

    [Fact]
    public void SimilarityResult_Success_WithUndefinedClassification_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SimilarityResult.Success((SimilarityClassification)999));
    }

    [Fact]
    public void SimilarityResult_Failure_WithUndefinedError_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => SimilarityResult.Failure((SchemaInputError)999));
    }

    [Fact]
    public void FingerprintResult_Failure_WithUndefinedError_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => FingerprintResult.Failure((SchemaInputError)999));
    }
}
