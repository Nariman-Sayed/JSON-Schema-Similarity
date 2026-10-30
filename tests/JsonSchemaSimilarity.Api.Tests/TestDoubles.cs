using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Tests;

/// <summary>
/// A minimal fingerprint type that is independent of the Core fakes. It lets the
/// API tests control the fingerprint value returned by a stubbed fingerprinter.
/// </summary>
internal sealed record StubFingerprint(string Value) : Fingerprint
{
    public override string Representation => Value;
}

/// <summary>
/// A stubbed <see cref="IFingerprinter"/> that returns a fixed result, so the
/// API tests do not depend on the fake fingerprint's checksum.
/// </summary>
internal sealed class StubFingerprinter(FingerprintResult result) : IFingerprinter
{
    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        return result;
    }
}

/// <summary>
/// A stubbed <see cref="ISimilarityComparer"/> that returns a fixed result, so
/// the API tests can deterministically produce a chosen score or a comparison
/// failure.
/// </summary>
internal sealed class StubSimilarityComparer(SimilarityResult result) : ISimilarityComparer
{
    public SimilarityResult Compare(Fingerprint left, Fingerprint right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return result;
    }
}
