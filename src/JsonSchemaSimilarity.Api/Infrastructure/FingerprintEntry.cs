using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>
/// One immutable entry in the in-memory fingerprint store.
/// </summary>
/// <param name="Id">The server-generated opaque identifier.</param>
/// <param name="Fingerprint">The fingerprint value used for comparisons.</param>
/// <param name="Algorithm">The algorithm name supplied when the entry was created.</param>
/// <param name="CreatedUtc">The UTC time at which the entry was created.</param>
/// <param name="SizeBytes">
/// The UTF-8 byte count of the fingerprint's textual representation, used for
/// the store's size accounting.
/// </param>
public sealed record FingerprintEntry(
    Guid Id,
    Fingerprint Fingerprint,
    string Algorithm,
    DateTimeOffset CreatedUtc,
    long SizeBytes);
