namespace JsonSchemaSimilarity.Api.Contracts;

/// <summary>
/// The response body for the algorithm listing endpoint.
/// </summary>
/// <remarks>
/// <paramref name="Algorithms"/> is sorted with
/// <see cref="StringComparer.OrdinalIgnoreCase"/>, so the order is stable and
/// deterministic regardless of the order in which the algorithms were
/// registered.
/// </remarks>
/// <param name="Default">
/// The name of the algorithm used when a request does not specify one.
/// </param>
/// <param name="Algorithms">The names of all registered algorithms.</param>
public sealed record ListAlgorithmsResponse(string Default, IReadOnlyList<string> Algorithms);
