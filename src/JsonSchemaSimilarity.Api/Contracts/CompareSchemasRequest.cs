namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The request body for the schema comparison endpoint.
/// </summary>
/// <remarks>
/// PROVISIONAL: the final HTTP representation of a schema is undecided (see
/// docs/architecture.md, section 6). For now each schema is carried as raw text.
/// The API does not parse the schema text as JSON syntax; malformed JSON in the
/// schema text is out of scope. Malformed JSON in the <em>HTTP request body</em>
/// is a different concern and is rejected before this type is bound.
/// </remarks>
/// <param name="LeftSchema">The first schema as raw text; required and non-empty.</param>
/// <param name="RightSchema">The second schema as raw text; required and non-empty.</param>
/// <param name="Algorithm">
/// Optional name of the algorithm to use. When omitted (or null/empty/whitespace),
/// the default algorithm ("fake") is used. Matching is case-insensitive.
/// </param>
/// <param name="IncludeMetrics">
/// Optional experimental flag. When true, the response includes a
/// <c>metrics</c> object with both representation sizes and timings; otherwise no
/// metrics property is emitted. Each size is the UTF-8 byte count of the
/// corresponding textual representation, not an in-memory or storage size. The
/// timings are single-call wall-clock measurements in the API layer with no
/// warm-up or repetition, so they are not a benchmark.
/// </param>
public sealed record CompareSchemasRequest(
    string? LeftSchema,
    string? RightSchema,
    string? Algorithm = null,
    bool? IncludeMetrics = null);
