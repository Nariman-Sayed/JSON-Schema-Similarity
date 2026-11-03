using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// Optional experimental metrics for a fingerprint operation. This type exists
/// only at the HTTP API boundary and is not part of the Core contracts.
/// </summary>
/// <remarks>
/// The size is the UTF-8 byte count of the textual
/// <see cref="Fingerprint.Representation"/>. It is NOT necessarily the
/// fingerprint's in-memory or storage size; an implementation may store its
/// fingerprint in a different form and produce the textual representation only
/// for external consumers.
///
/// The timing is a single-call wall-clock measurement taken in the API layer.
/// There is no warm-up or repetition. It is NOT a benchmark and must not be used
/// to compare algorithms or to make performance claims.
/// </remarks>
/// <param name="RepresentationSizeBytes">
/// The UTF-8 byte count of the textual fingerprint representation, not its
/// in-memory or storage size.
/// </param>
/// <param name="FingerprintMilliseconds">
/// The wall-clock duration of the fingerprint call in the API layer, with no
/// warm-up or repetition. Not a benchmark.
/// </param>
public sealed record FingerprintMetrics(
    int RepresentationSizeBytes,
    double FingerprintMilliseconds);
