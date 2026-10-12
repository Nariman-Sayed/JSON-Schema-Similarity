using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests;

public class FakeSimilarityComparerTests
{
    [Fact]
    public void Compare_SameFingerprintInstance_ReturnsMaximumScore()
    {
        ISimilarityComparer comparer = new FakeSimilarityComparer();
        var fingerprint = new FakeFingerprintValue("token");

        SimilarityResult result = comparer.Compare(fingerprint, fingerprint);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(SimilarityResult.MaximumScore, result.Score);
    }

    [Fact]
    public void Compare_EqualTokensInSeparateInstances_ReturnsMaximumScore()
    {
        ISimilarityComparer comparer = new FakeSimilarityComparer();

        SimilarityResult result = comparer.Compare(
            new FakeFingerprintValue("token"),
            new FakeFingerprintValue("token"));

        Assert.True(result.IsSuccess);
        Assert.Equal(SimilarityResult.MaximumScore, result.Score);
    }

    [Fact]
    public void Compare_DifferentTokens_ReturnsMinimumScore()
    {
        ISimilarityComparer comparer = new FakeSimilarityComparer();

        SimilarityResult result = comparer.Compare(
            new FakeFingerprintValue("token-a"),
            new FakeFingerprintValue("token-b"));

        Assert.True(result.IsSuccess);
        Assert.Equal(SimilarityResult.MinimumScore, result.Score);
    }

    [Fact]
    public void Compare_IncompatibleFingerprint_ReturnsFailure()
    {
        ISimilarityComparer comparer = new FakeSimilarityComparer();

        SimilarityResult result = comparer.Compare(
            new StubFingerprint("token"),
            new FakeFingerprintValue("token"));

        Assert.False(result.IsSuccess);
        Assert.Null(result.Score);
        Assert.Equal(SimilarityError.IncompatibleFingerprints, result.Error);
    }

    [Fact]
    public void Compare_NullArguments_Throw()
    {
        ISimilarityComparer comparer = new FakeSimilarityComparer();
        var fingerprint = new FakeFingerprintValue("token");

        Assert.Throws<ArgumentNullException>(() => comparer.Compare(null!, fingerprint));
        Assert.Throws<ArgumentNullException>(() => comparer.Compare(fingerprint, null!));
    }
}
