using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests;

/// <summary>
/// A minimal fingerprint type that is independent of the Core fakes. It exists
/// only to prove that consumers work through the contracts.
/// </summary>
internal sealed record StubFingerprint(string Value) : Fingerprint
{
    public override string Representation => Value;
}

/// <summary>
/// A minimal <see cref="IFingerprinter"/> implementation that does not use the
/// Core fakes.
/// </summary>
internal sealed class StubFingerprinter : IFingerprinter
{
    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        return FingerprintResult.Success(new StubFingerprint(schema.RawJson));
    }
}

/// <summary>
/// A minimal <see cref="ISimilarityComparer"/> implementation that does not use
/// the Core fakes. It scores equality of the fingerprint representations.
/// </summary>
internal sealed class StubSimilarityComparer : ISimilarityComparer
{
    public SimilarityResult Compare(Fingerprint left, Fingerprint right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        decimal score = string.Equals(left.Representation, right.Representation, StringComparison.Ordinal)
            ? SimilarityResult.MaximumScore
            : SimilarityResult.MinimumScore;

        return SimilarityResult.Success(score);
    }
}
