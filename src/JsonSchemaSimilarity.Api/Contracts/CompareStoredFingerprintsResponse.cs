namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The response body for comparing two stored fingerprints.
/// </summary>
/// <param name="Score">The similarity score, 0 through 100 inclusive.</param>
/// <param name="Algorithm">
/// The algorithm stored with the compared entries. Both entries are guaranteed
/// to use the same algorithm, compared case-insensitively.
/// </param>
public sealed record CompareStoredFingerprintsResponse(decimal Score, string Algorithm);
