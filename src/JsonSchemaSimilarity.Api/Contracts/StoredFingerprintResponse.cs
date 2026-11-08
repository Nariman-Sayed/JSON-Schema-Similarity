namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The response body for a stored fingerprint entry.
/// </summary>
/// <remarks>
/// The response exposes the fingerprint's textual representation, never the
/// fingerprint object or the original schema text.
/// </remarks>
/// <param name="Id">The server-generated entry identifier.</param>
/// <param name="Algorithm">The algorithm name stored with the entry.</param>
/// <param name="Representation">The fingerprint's textual representation.</param>
/// <param name="CreatedUtc">The UTC creation time.</param>
public sealed record StoredFingerprintResponse(
    Guid Id,
    string Algorithm,
    string Representation,
    DateTimeOffset CreatedUtc);
