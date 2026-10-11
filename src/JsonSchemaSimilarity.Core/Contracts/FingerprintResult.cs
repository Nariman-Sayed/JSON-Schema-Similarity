namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The outcome of a fingerprinting operation: either a success carrying a
/// fingerprint or a failure carrying an error category.
/// </summary>
/// <remarks>
/// Exactly one of <see cref="Fingerprint"/> and <see cref="Error"/> is non-null.
/// Use <see cref="IsSuccess"/> to distinguish the two cases. Application
/// workflows (and later the API layer) can branch on this result instead of
/// relying on exceptions for expected failures.
/// </remarks>
public sealed class FingerprintResult
{
    private FingerprintResult(Fingerprint? fingerprint, SchemaInputError? error)
    {
        Fingerprint = fingerprint;
        Error = error;
    }

    /// <summary>Gets a value indicating whether the operation succeeded.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Gets the produced fingerprint when <see cref="IsSuccess"/> is true; otherwise null.</summary>
    public Fingerprint? Fingerprint { get; }

    /// <summary>Gets the failure category when <see cref="IsSuccess"/> is false; otherwise null.</summary>
    public SchemaInputError? Error { get; }

    /// <summary>Creates a successful result carrying <paramref name="fingerprint"/>.</summary>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="fingerprint"/> is null.</exception>
    public static FingerprintResult Success(Fingerprint fingerprint)
    {
        ArgumentNullException.ThrowIfNull(fingerprint);
        return new FingerprintResult(fingerprint, null);
    }

    /// <summary>Creates a failed result carrying <paramref name="error"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="error"/> is an undefined value.
    /// </exception>
    public static FingerprintResult Failure(SchemaInputError error)
    {
        if (!Enum.IsDefined(error))
        {
            throw new ArgumentOutOfRangeException(
                nameof(error),
                error,
                "The error category must be a defined SchemaInputError value.");
        }

        return new FingerprintResult(null, error);
    }
}
