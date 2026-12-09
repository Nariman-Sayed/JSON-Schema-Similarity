using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Tests.Contracts;

namespace JsonSchemaSimilarity.Core.Tests;

/// <summary>
/// Records pending expectations about the MinHash worked example. Every fact is
/// deliberately skipped, for one of two reasons: the fact documents current
/// MinHash behaviour that the optional compact or exactness contract tests
/// would reject, or it describes an expectation that no current implementation
/// satisfies. Each claim was checked with a throwaway run that is not part of
/// this commit. Do not unskip a fact to make a change pass; unskip it only to
/// re-check the recorded behaviour, or when an implementation is fixed so that
/// the fact belongs in the contract test classes instead.
/// </summary>
public class PendingAlgorithmExpectations
{
    private const string MinimumZeroSchema = ExactnessContractTests.MinimumZeroSchema;
    private const string MinimumEighteenSchema = ExactnessContractTests.MinimumEighteenSchema;
    private const string MaxLengthTenSchema = ExactnessContractTests.MaxLengthTenSchema;
    private const string MaxLengthTwentySchema = ExactnessContractTests.MaxLengthTwentySchema;

    [Fact(Skip = "Pending expectation, confirmed with a throwaway run: the MinHash representation is longer than 100 characters today (for example 1338 characters for a one-property object schema), so MinHash cannot join the compact fingerprint contract tests yet.")]
    public void MinHash_Representation_IsLongerThan100Characters()
    {
        IFingerprinter fingerprinter = new MinHashFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(MinimumZeroSchema));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Fingerprint);
        Assert.True(result.Fingerprint!.Representation.Length > 100);
    }

    [Fact(Skip = "Pending expectation, confirmed with a throwaway run: MinHash gives 100 for schemas that differ only in a minimum value, so it cannot join the exactness contract tests yet.")]
    public void MinHash_SchemasDifferingOnlyInAMinimumValue_Score100()
    {
        IFingerprinter fingerprinter = new MinHashFingerprinter();
        ISimilarityComparer comparer = new MinHashSimilarityComparer();

        FingerprintResult left = fingerprinter.Fingerprint(new JsonSchemaDocument(MinimumZeroSchema));
        FingerprintResult right = fingerprinter.Fingerprint(new JsonSchemaDocument(MinimumEighteenSchema));

        Assert.True(left.IsSuccess);
        Assert.NotNull(left.Fingerprint);
        Assert.True(right.IsSuccess);
        Assert.NotNull(right.Fingerprint);

        SimilarityResult result = comparer.Compare(left.Fingerprint!, right.Fingerprint!);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(SimilarityResult.MaximumScore, result.Score);
    }

    [Fact(Skip = "Pending expectation, not met by any current implementation: a throwaway run showed MinHash gives 100 and the fake gives 0 for a changed constraint value, so nothing scores above 90 and below 100 today. Kept until an implementation satisfies it or the expectation is dropped.")]
    public void ChangedConstraintValue_ScoresAbove90AndBelow100()
    {
        IFingerprinter fingerprinter = new MinHashFingerprinter();
        ISimilarityComparer comparer = new MinHashSimilarityComparer();

        AssertChangedConstraintValueScoresAbove90AndBelow100(
            fingerprinter, comparer, MinimumZeroSchema, MinimumEighteenSchema);
        AssertChangedConstraintValueScoresAbove90AndBelow100(
            fingerprinter, comparer, MaxLengthTenSchema, MaxLengthTwentySchema);
    }

    private static void AssertChangedConstraintValueScoresAbove90AndBelow100(
        IFingerprinter fingerprinter,
        ISimilarityComparer comparer,
        string leftSchema,
        string rightSchema)
    {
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
        Assert.True(result.Score.Value > 90m);
        Assert.True(result.Score.Value < SimilarityResult.MaximumScore);
    }
}
