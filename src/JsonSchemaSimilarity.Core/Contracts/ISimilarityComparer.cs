namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The application-facing similarity operation.
/// </summary>
/// <remarks>
/// PROVISIONAL: this contract follows the project direction of comparing two
/// fingerprints rather than two original schemas, so that the expensive work is
/// done once per schema and each comparison is cheap and independent of the size
/// of the original schemas. The exact comparison algorithm and the meaning of a
/// score remain open research questions (see docs/contracts.md). This interface
/// defines the responsibility only, so a real research implementation can replace
/// the fake implementation later without changing application workflows.
/// </remarks>
public interface ISimilarityComparer
{
    /// <summary>
    /// Compares two fingerprints and reports a provisional similarity score.
    /// </summary>
    /// <param name="left">The first fingerprint.</param>
    /// <param name="right">The second fingerprint.</param>
    /// <returns>
    /// A <see cref="SimilarityResult"/> that is either a success carrying a score
    /// or a failure describing why the operation could not complete.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    SimilarityResult Compare(Fingerprint left, Fingerprint right);
}
