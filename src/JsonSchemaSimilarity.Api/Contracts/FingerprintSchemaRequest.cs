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
public sealed record FingerprintSchemaRequest(string? Schema);
