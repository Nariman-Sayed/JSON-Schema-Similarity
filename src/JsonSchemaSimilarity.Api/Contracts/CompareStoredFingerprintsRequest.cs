namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The request body for comparing two stored fingerprints by identifier.
/// </summary>
/// <param name="LeftId">The first stored fingerprint identifier.</param>
/// <param name="RightId">The second stored fingerprint identifier.</param>
public sealed record CompareStoredFingerprintsRequest(Guid LeftId, Guid RightId);
