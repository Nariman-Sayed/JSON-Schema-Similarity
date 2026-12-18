namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// The outcome of one canonicalize run.
/// </summary>
/// <param name="CanonicalJson">
/// The canonical JSON text written to standard output by the tool. Trailing
/// whitespace is removed.
/// </param>
/// <param name="DetectedSchema">The $schema value as written in the input document.</param>
/// <param name="BlazeCommit">The Blaze commit text from the options, or null when it was not set.</param>
public sealed record BlazeCanonicalizationResult(
    string CanonicalJson,
    string DetectedSchema,
    string? BlazeCommit);
