namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The request body for the fingerprinting endpoint.
/// </summary>
/// <remarks>
/// PROVISIONAL: the final HTTP representation of a schema is undecided (see
/// docs/architecture.md, section 6). For now the schema is carried as raw text.
/// The API does not parse the text as JSON syntax; malformed JSON in the schema
/// text is out of scope for this endpoint. Malformed JSON in the <em>HTTP request
/// body</em> is a different concern and is rejected before this type is bound.
/// </remarks>
/// <param name="Schema">The schema as raw text; required and non-empty.</param>
/// <param name="Algorithm">
/// Optional name of the algorithm to use. When omitted (or null/empty/whitespace),
/// the default algorithm ("fake") is used. Matching is case-insensitive.
/// </param>
/// <param name="IncludeMetrics">
/// Optional experimental flag. When true, the response includes a
/// <c>metrics</c> object with the representation size and fingerprint timing;
/// otherwise no metrics property is emitted. The size is the UTF-8 byte count of
/// the textual representation, not an in-memory or storage size. The timing is a
/// single-call wall-clock measurement in the API layer with no warm-up or
/// repetition, so it is not a benchmark.
/// </param>
public sealed record FingerprintSchemaRequest(
    string? Schema,
    string? Algorithm = null,
    bool? IncludeMetrics = null);
