using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Optional contract tests for score exactness: the same text scores the
/// maximum, and a change to a single constraint value is detected, scoring
/// strictly below the maximum.
/// </summary>
/// <remarks>
/// This is an OPTIONAL expectation, stricter than
/// <see cref="SimilarityComparerContractTests"/>. The base similarity contract
/// tests do not assign a meaning to scores; these tests give the score a
/// minimal meaning, and an implementation joins them only if its owner accepts
/// that meaning (see docs/adding-an-algorithm.md, section 7).
///
/// Case 1: fingerprinting the same text twice and comparing the two
/// fingerprints returns the maximum score (100).
/// Case 2: two schemas that differ only in one constraint value
/// ("minimum": 0 versus 18, "maxLength": 10 versus 20) return a score strictly
/// below 100.
///
/// To test an implementation, derive a small sealed subclass that overrides
/// <see cref="CreateFingerprinter"/> and <see cref="CreateComparer"/>; see
/// <see cref="FakeExactnessContractTests"/>.
/// </remarks>
public abstract class ExactnessContractTests
{
    public const string MinimumZeroSchema =
        """{"type":"object","properties":{"price":{"type":"number","minimum":0}}}""";
    public const string MinimumEighteenSchema =
        """{"type":"object","properties":{"price":{"type":"number","minimum":18}}}""";
    public const string MaxLengthTenSchema = """{"type":"string","maxLength":10}""";
    public const string MaxLengthTwentySchema = """{"type":"string","maxLength":20}""";

    /// <summary>
    /// Creates the fingerprinter whose fingerprints are fed to the comparer
    /// under test. The two operations of one algorithm belong together.
    /// </summary>
    protected abstract IFingerprinter CreateFingerprinter();

    /// <summary>Creates the comparer under test.</summary>
    protected abstract ISimilarityComparer CreateComparer();

    [Fact]
    public void Compare_SameTextFingerprintedTwice_ReturnsMaximumScore()
    {
        IFingerprinter fingerprinter = CreateFingerprinter();
        ISimilarityComparer comparer = CreateComparer();

        FingerprintResult first = fingerprinter.Fingerprint(new JsonSchemaDocument(MinimumZeroSchema));
        FingerprintResult second = fingerprinter.Fingerprint(new JsonSchemaDocument(MinimumZeroSchema));

        Assert.True(first.IsSuccess);
        Assert.NotNull(first.Fingerprint);
        Assert.True(second.IsSuccess);
        Assert.NotNull(second.Fingerprint);

        SimilarityResult result = comparer.Compare(first.Fingerprint!, second.Fingerprint!);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.NotNull(result.Score);
        Assert.Equal(SimilarityResult.MaximumScore, result.Score);
    }

    /// <summary>
    /// Pairs of schemas that differ in exactly one constraint value.
    /// </summary>
    public static TheoryData<string, string> SchemasDifferingInOneConstraintValue => new()
    {
        { MinimumZeroSchema, MinimumEighteenSchema },
        { MaxLengthTenSchema, MaxLengthTwentySchema },
    };

    [Theory]
    [MemberData(nameof(SchemasDifferingInOneConstraintValue))]
    public void Compare_SchemasDifferingInOneConstraintValue_ReturnsScoreBelowMaximum(
        string leftSchema,
        string rightSchema)
    {
        IFingerprinter fingerprinter = CreateFingerprinter();
        ISimilarityComparer comparer = CreateComparer();

        FingerprintResult left = fingerprinter.Fingerprint(new JsonSchemaDocument(leftSchema));
        FingerprintResult right = fingerprinter.Fingerprint(new JsonSchemaDocument(rightSchema));

        Assert.True(left.IsSuccess);
        Assert.NotNull(left.Fingerprint);
        Assert.True(right.IsSuccess);
        Assert.NotNull(right.Fingerprint);

        SimilarityResult result = comparer.Compare(left.Fingerprint!, right.Fingerprint!);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.NotNull(result.Score);
        Assert.True(result.Score.Value < SimilarityResult.MaximumScore);
    }
}
