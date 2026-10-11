namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The application-facing similarity operation.
/// </summary>
/// <remarks>
/// PROVISIONAL: whether similarity compares schemas, fingerprints, or another
/// representation is undecided, and the meaning of a result is not established
/// (see docs/contracts.md). This interface defines the responsibility only, so a
/// real research implementation can replace the fake implementation later
/// without changing application workflows.
/// </remarks>
public interface ISimilarity
{
    /// <summary>
    /// Compares two schemas and reports a provisional similarity classification.
    /// </summary>
    /// <param name="left">The first schema.</param>
    /// <param name="right">The second schema.</param>
    /// <returns>
    /// A <see cref="SimilarityResult"/> that is either a success carrying a
    /// classification or a failure describing why the operation could not
    /// complete.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    SimilarityResult Compare(JsonSchemaDocument left, JsonSchemaDocument right);
}
