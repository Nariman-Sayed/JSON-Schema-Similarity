namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The request body for the canonicalization endpoint.
/// </summary>
/// <param name="Schema">The schema as raw text; required and non-empty.</param>
public sealed record CanonicalizeSchemaRequest(string? Schema);

/// <summary>
/// The response body for a successful canonicalization.
/// </summary>
/// <param name="CanonicalJson">The canonical JSON text written by Blaze.</param>
/// <param name="DetectedSchema">The <c>$schema</c> value as written in the input.</param>
/// <param name="BlazeCommit">
/// The configured Blaze commit text, or null when it was not configured. It is
/// provenance text, not a verified runtime property of the binary.
/// </param>
public sealed record CanonicalizeSchemaResponse(
    string CanonicalJson,
    string DetectedSchema,
    string? BlazeCommit);
