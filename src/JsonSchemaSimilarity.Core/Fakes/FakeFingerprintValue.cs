using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Fakes;

/// <summary>
/// Concrete fingerprint produced by <see cref="FakeFingerprinter"/>.
/// </summary>
/// <remarks>
/// PROVISIONAL test data. <paramref name="Token"/> is an opaque,
/// implementation-defined fake value. It must not be interpreted as a real
/// schema fingerprint, and equal tokens must not be treated as proof of
/// semantic equivalence.
/// </remarks>
/// <param name="Token">The deterministic fake token.</param>
public sealed record FakeFingerprintValue(string Token) : Fingerprint
{
    /// <inheritdoc />
    public override string Representation => Token;
}
