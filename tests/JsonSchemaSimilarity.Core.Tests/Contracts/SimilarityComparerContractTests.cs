using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Reusable contract tests for any <see cref="ISimilarityComparer"/> implementation.
/// </summary>
/// <remarks>
/// These tests assert only behaviour that the contracts document (see
/// docs/contracts.md and the XML documentation of the Core contract types): a
/// successful comparison carries a score in the documented range 0 to 100
/// inclusive, and fingerprints that do not share a comparable representation
/// fail with <see cref="SimilarityError.IncompatibleFingerprints"/>.
///
/// One score property is asserted in addition to the documented range:
/// comparing a fingerprint with itself returns the maximum score. This is a
/// software-facing expectation for implementations that join these contract
/// tests, not a claim about scores of different schemas.
///
/// Deliberately NOT asserted here: the meaning of a score for different
/// fingerprints, symmetry or any other mathematical property of the comparison,
/// and null-argument behaviour. These are undocumented or explicitly undecided
/// (docs/contracts.md, section 3).
///
/// To test a new implementation, derive a small sealed subclass that overrides
/// <see cref="CreateFingerprinter"/> and <see cref="CreateComparer"/>; xUnit runs
/// the inherited tests against it. By default the compatible fingerprints used in
/// these tests are produced by fingerprinting <see cref="SampleSchema"/> twice
/// with the fingerprinter returned by <see cref="CreateFingerprinter"/>; override
/// <see cref="CreateCompatibleFingerprints"/> only if a comparer needs its input
/// produced differently.
/// </remarks>
public abstract class SimilarityComparerContractTests
{
    /// <summary>Sample schema text used to produce compatible fingerprints.</summary>
    protected const string SampleSchema = """{"type":"object","properties":{"id":{"type":"string"}}}""";

    /// <summary>Creates the comparer under test.</summary>
    protected abstract ISimilarityComparer CreateComparer();

    /// <summary>
    /// Creates the fingerprinter whose fingerprints are compatible with the
    /// comparer under test. The two operations of one algorithm belong together:
    /// the comparer is expected to accept the fingerprints this fingerprinter
    /// produces.
    /// </summary>
    protected abstract IFingerprinter CreateFingerprinter();

    /// <summary>
    /// Produces two fingerprints that the comparer under test must be able to
    /// compare, by fingerprinting the same schema text twice with the matching
    /// fingerprinter.
    /// </summary>
    protected virtual (Fingerprint Left, Fingerprint Right) CreateCompatibleFingerprints()
    {
        IFingerprinter fingerprinter = CreateFingerprinter();

        FingerprintResult left = fingerprinter.Fingerprint(new JsonSchemaDocument(SampleSchema));
        FingerprintResult right = fingerprinter.Fingerprint(new JsonSchemaDocument(SampleSchema));

        Assert.True(left.IsSuccess);
        Assert.NotNull(left.Fingerprint);
        Assert.True(right.IsSuccess);
        Assert.NotNull(right.Fingerprint);

        return (left.Fingerprint!, right.Fingerprint!);
    }

    [Fact]
    public void Compare_CompatibleFingerprints_ReturnsScoreWithinDocumentedRange()
    {
        ISimilarityComparer comparer = CreateComparer();
        (Fingerprint left, Fingerprint right) = CreateCompatibleFingerprints();

        SimilarityResult result = comparer.Compare(left, right);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.NotNull(result.Score);
        Assert.InRange(result.Score.Value, SimilarityResult.MinimumScore, SimilarityResult.MaximumScore);
    }

    [Fact]
    public void Compare_FingerprintComparedWithItself_ReturnsMaximumScore()
    {
        // One fingerprint compared with itself: the maximum score. This uses a
        // single fingerprint instance for both sides, so it holds even when a
        // comparer treats equal-value fingerprints as unequal.
        ISimilarityComparer comparer = CreateComparer();
        (Fingerprint fingerprint, _) = CreateCompatibleFingerprints();

        SimilarityResult result = comparer.Compare(fingerprint, fingerprint);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.NotNull(result.Score);
        Assert.Equal(SimilarityResult.MaximumScore, result.Score);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Compare_ForeignFingerprintType_ReturnsIncompatibleFingerprintsFailure(
        bool replaceLeft,
        bool replaceRight)
    {
        // A fingerprint type that the comparer was not built for does not share a
        // comparable representation with the algorithm's own fingerprints.
        ISimilarityComparer comparer = CreateComparer();
        (Fingerprint left, Fingerprint right) = CreateCompatibleFingerprints();

        if (replaceLeft)
        {
            left = new ForeignFingerprint("foreign-left");
        }

        if (replaceRight)
        {
            right = new ForeignFingerprint("foreign-right");
        }

        SimilarityResult result = comparer.Compare(left, right);

        Assert.False(result.IsSuccess);
        Assert.Null(result.Score);
        Assert.Equal(SimilarityError.IncompatibleFingerprints, result.Error);
    }

    /// <summary>
    /// A fingerprint type defined in this test project that is deliberately not
    /// one of the algorithm's own types. It exists only to exercise how a
    /// comparer reacts to a fingerprint it cannot interpret.
    /// </summary>
    private sealed record ForeignFingerprint(string Value) : Fingerprint
    {
        public override string Representation => Value;
    }
}
