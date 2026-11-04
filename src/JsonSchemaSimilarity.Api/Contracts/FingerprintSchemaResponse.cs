using System.Text.Json.Serialization;

namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The response body for a successful fingerprinting operation.
/// </summary>
/// <remarks>
/// PROVISIONAL: <paramref name="Representation"/> is the fingerprint's textual
/// representation as defined by the current fingerprinter. With the fake
/// implementation it is a deterministic placeholder token, not a real schema
/// fingerprint. Equal representations must not be read as proof of semantic
/// JSON Schema equivalence (see docs/contracts.md).
///
/// <paramref name="Metrics"/> is optional experimental metadata. It is null
/// unless the request set <c>includeMetrics</c> to true, and it is omitted from
/// the JSON response when null.
/// </remarks>
/// <param name="Representation">The fingerprint's textual representation.</param>
/// <param name="Metrics">
/// Optional experimental metrics. Size is the UTF-8 byte count of the textual
/// representation, not an in-memory or storage size. Timing is a single-call
/// wall-clock measurement in the API layer with no warm-up or repetition, so it
/// is not a benchmark.
/// </param>
public sealed record FingerprintSchemaResponse(
    string Representation,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    FingerprintMetrics? Metrics = null);
