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
/// A deliberately non-conforming <see cref="IFingerprinter"/> whose fingerprint
/// representation is always 150 characters long. It exists only to prove that
/// the compact fingerprint contract tests reject implementations that break the
/// 100 character rule. Do not use it in other tests.
/// </summary>
internal sealed class BadLongFingerprinter : IFingerprinter
{
    public const int RepresentationLength = 150;

    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);
        return FingerprintResult.Success(new StubFingerprint(new string('x', RepresentationLength)));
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

/// <summary>
/// A deliberately non-conforming <see cref="ISimilarityComparer"/> that returns
/// the maximum score for every pair of fingerprints. It exists only to prove
/// that the exactness contract tests reject implementations that cannot detect
/// a changed schema. Do not use it in other tests.
/// </summary>
internal sealed class AlwaysHundredComparer : ISimilarityComparer
{
    public SimilarityResult Compare(Fingerprint left, Fingerprint right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return SimilarityResult.Success(SimilarityResult.MaximumScore);
    }
}
