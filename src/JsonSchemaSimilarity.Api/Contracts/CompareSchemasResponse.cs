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
/// </remarks>
/// <param name="Score">The similarity score, 0 through 100 inclusive.</param>
public sealed record CompareSchemasResponse(decimal Score);
