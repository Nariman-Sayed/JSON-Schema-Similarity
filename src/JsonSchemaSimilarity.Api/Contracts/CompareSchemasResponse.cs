using System.Text.Json.Serialization;

namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The response body for a successful schema comparison.
/// </summary>
/// <remarks>
/// PROVISIONAL: <paramref name="Score"/> is the current similarity score in the
/// range 0 through 100 inclusive (see docs/contracts.md). With the fake
/// implementation it is the maximum score when the fake fingerprint tokens match
/// exactly and the minimum score otherwise. It is NOT a semantic similarity
/// measure and must not be presented as a research result.
///
/// <paramref name="Metrics"/> is optional experimental metadata. It is null
/// unless the request set <c>includeMetrics</c> to true, and it is omitted from
/// the JSON response when null.
/// </remarks>
/// <param name="Score">The similarity score, 0 through 100 inclusive.</param>
/// <param name="Metrics">
/// Optional experimental metrics. Each size is the UTF-8 byte count of the
/// corresponding textual representation, not an in-memory or storage size.
/// Timings are single-call wall-clock measurements in the API layer with no
/// warm-up or repetition, so they are not a benchmark.
/// </param>
public sealed record CompareSchemasResponse(
    decimal Score,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    CompareMetrics? Metrics = null);
