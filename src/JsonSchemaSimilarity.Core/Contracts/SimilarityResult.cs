namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The outcome of a similarity operation: either a success carrying a
/// classification or a failure carrying an error category.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Classification"/> and <see cref="Error"/> is
/// non-null. Use <see cref="IsSuccess"/> to distinguish the two cases.
/// </remarks>
public sealed class SimilarityResult
{
    private SimilarityResult(SimilarityClassification? classification, SchemaInputError? error)
    {
        Classification = classification;
        Error = error;
    }

    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Gets the classification when <see cref="IsSuccess"/> is true; otherwise null.</summary>
    public SimilarityClassification? Classification { get; }

    /// <summary>Gets the failure category when <see cref="IsSuccess"/> is false; otherwise null.</summary>
    public SchemaInputError? Error { get; }

    /// <summary>Creates a successful result carrying <paramref name="classification"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="classification"/> is
    /// <see cref="SimilarityClassification.Unknown"/> or an undefined value.
    /// </exception>
    public static SimilarityResult Success(SimilarityClassification classification)
    {
        if (classification == SimilarityClassification.Unknown || !Enum.IsDefined(classification))
        {
            throw new ArgumentOutOfRangeException(
                nameof(classification),
                classification,
                "A successful similarity result requires a defined classification other than Unknown.");
        }

        return new SimilarityResult(classification, null);
    }

    /// <summary>Creates a failed result carrying <paramref name="error"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="error"/> is an undefined value.
    /// </exception>
    public static SimilarityResult Failure(SchemaInputError error)
    {
        if (!Enum.IsDefined(error))
        {
            throw new ArgumentOutOfRangeException(
                nameof(error),
                error,
                "The error category must be a defined SchemaInputError value.");
        }

        return new SimilarityResult(null, error);
    }
}
