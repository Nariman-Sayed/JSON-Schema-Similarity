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
/// </remarks>
/// <param name="Representation">The fingerprint's textual representation.</param>
public sealed record FingerprintSchemaResponse(string Representation);
