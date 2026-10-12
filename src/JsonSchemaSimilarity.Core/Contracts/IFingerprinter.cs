namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The application-facing fingerprinting operation.
/// </summary>
/// <remarks>
/// PROVISIONAL: the concrete schema input type, the fingerprint representation,
/// and any algorithm/version metadata remain undecided (see docs/contracts.md).
/// This interface defines the responsibility only, so a real research
/// implementation can replace the fake implementation later without changing
/// application workflows.
/// </remarks>
public interface IFingerprinter
{
    /// <summary>
    /// Produces a fingerprint for the supplied schema.
    /// </summary>
    /// <param name="schema">The schema to fingerprint.</param>
    /// <returns>
    /// A <see cref="FingerprintResult"/> that is either a success carrying an
    /// opaque <see cref="Fingerprint"/> or a failure describing why the operation
    /// could not complete.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="schema"/> is null.</exception>
    FingerprintResult Fingerprint(JsonSchemaDocument schema);
}
