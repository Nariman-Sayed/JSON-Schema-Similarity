namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The outcome of a similarity operation: either a success carrying a numeric
/// score or a failure carrying an error category.
/// </summary>
/// <remarks>
/// PROVISIONAL: the range and meaning of the score are a contract decision, not a
/// finalized research result (see docs/contracts.md). The score is a percentage
/// between <see cref="MinimumScore"/> and <see cref="MaximumScore"/> inclusive.
/// The numeric type and range may change once the research algorithm and its
/// scoring model are defined.
///
/// Exactly one of <see cref="Score"/> and <see cref="Error"/> is non-null. Use
/// <see cref="IsSuccess"/> to distinguish the two cases. Application workflows
/// (and later the API layer) can branch on this result instead of relying on
/// exceptions for expected failures.
/// </remarks>
public sealed class SimilarityResult
{
    /// <summary>The lowest permitted similarity score.</summary>
    public const decimal MinimumScore = 0m;

    /// <summary>The highest permitted similarity score.</summary>
    public const decimal MaximumScore = 100m;

    private SimilarityResult(decimal? score, SimilarityError? error)
    {
        Score = score;
        Error = error;
    }

    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Gets the score when <see cref="IsSuccess"/> is true; otherwise null.</summary>
    public decimal? Score { get; }

    /// <summary>Gets the failure category when <see cref="IsSuccess"/> is false; otherwise null.</summary>
    public SimilarityError? Error { get; }

    /// <summary>Creates a successful result carrying <paramref name="score"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="score"/> is outside the range
    /// <see cref="MinimumScore"/> to <see cref="MaximumScore"/> inclusive.
    /// </exception>
    public static SimilarityResult Success(decimal score)
    {
        if (score < MinimumScore || score > MaximumScore)
        {
            throw new ArgumentOutOfRangeException(
                nameof(score),
                score,
                $"The similarity score must be between {MinimumScore} and {MaximumScore} inclusive.");
        }

        return new SimilarityResult(score, null);
    }

    /// <summary>Creates a failed result carrying <paramref name="error"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="error"/> is an undefined value.
    /// </exception>
    public static SimilarityResult Failure(SimilarityError error)
    {
        if (!Enum.IsDefined(error))
        {
            throw new ArgumentOutOfRangeException(
                nameof(error),
                error,
                "The error category must be a defined SimilarityError value.");
        }

        return new SimilarityResult(null, error);
    }
}
