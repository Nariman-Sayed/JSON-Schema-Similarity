using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// Optional experimental metrics for a schema comparison operation. This type
/// exists only at the HTTP API boundary and is not part of the Core contracts.
/// </summary>
/// <remarks>
/// Each size is the UTF-8 byte count of the corresponding textual
/// <see cref="Fingerprint.Representation"/>. It is NOT necessarily the
/// fingerprint's in-memory or storage size; an implementation may store its
/// fingerprint in a different form and produce the textual representation only
/// for external consumers.
///
/// The timings are single-call wall-clock measurements taken in the API layer.
/// There is no warm-up or repetition. They are NOT a benchmark and must not be
/// used to compare algorithms or to make performance claims.
/// </remarks>
/// <param name="LeftRepresentationSizeBytes">
/// The UTF-8 byte count of the left schema's textual fingerprint representation,
/// not its in-memory or storage size.
/// </param>
/// <param name="RightRepresentationSizeBytes">
/// The UTF-8 byte count of the right schema's textual fingerprint representation,
/// not its in-memory or storage size.
/// </param>
/// <param name="FingerprintMilliseconds">
/// The combined wall-clock duration of both fingerprint calls in the API layer,
/// with no warm-up or repetition. Not a benchmark.
/// </param>
/// <param name="CompareMilliseconds">
/// The wall-clock duration of the comparison call in the API layer, with no
/// warm-up or repetition. Not a benchmark.
/// </param>
public sealed record CompareMetrics(
    int LeftRepresentationSizeBytes,
    int RightRepresentationSizeBytes,
    double FingerprintMilliseconds,
    double CompareMilliseconds);
