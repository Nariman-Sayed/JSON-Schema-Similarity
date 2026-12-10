namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Canonicalizes JSON Schema text by running the Blaze canonicalize tool.
/// </summary>
/// <remarks>
/// The command shape follows docs/research/blaze-canonicalization/run_all.sh:
/// the canonicalize binary receives the path of one schema file and writes the
/// canonical JSON to standard output. No command line flags are assumed.
/// </remarks>
public interface IBlazeCanonicalizer
{
    /// <summary>
    /// Canonicalizes the supplied schema text.
    /// </summary>
    /// <param name="schemaJson">The schema text to canonicalize.</param>
    /// <returns>
    /// A result with the canonical JSON text, the detected $schema value, and
    /// the Blaze commit text from the options when it was set.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="schemaJson"/> is null.</exception>
    /// <exception cref="InvalidSchemaException">Thrown when the text is not JSON or not a JSON object.</exception>
    /// <exception cref="UnsupportedDraftException">Thrown when the $schema member is missing or declares an unsupported draft.</exception>
    /// <exception cref="BlazeNotFoundException">Thrown when the executable is not configured or not found.</exception>
    /// <exception cref="BlazeFailedException">Thrown when the process exits with a non-zero exit code.</exception>
    /// <exception cref="BlazeTimeoutException">Thrown when the process does not finish within the configured timeout.</exception>
    BlazeCanonicalizationResult Canonicalize(string schemaJson);
}
