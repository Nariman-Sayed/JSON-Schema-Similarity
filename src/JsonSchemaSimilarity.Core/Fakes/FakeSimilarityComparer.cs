using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Fakes;

/// <summary>
/// A deterministic test double for <see cref="ISimilarityComparer"/>.
/// </summary>
/// <remarks>
/// This is NOT a research algorithm and its output has no scientific meaning. It
/// exists only to exercise the application workflow (see docs/contracts.md,
/// section 4).
///
/// Behaviour:
/// - It compares two fingerprints produced by <see cref="FakeFingerprinter"/>
///   (<see cref="FakeFingerprintValue"/>). If either fingerprint is of another
///   type, it returns a failure with
///   <see cref="SimilarityError.IncompatibleFingerprints"/>.
/// - Equal tokens yield <see cref="SimilarityResult.MaximumScore"/>; different
///   tokens yield <see cref="SimilarityResult.MinimumScore"/>.
///
/// Because the fake fingerprint is a lossy checksum, a maximum score means the
/// two tokens matched exactly. It does NOT mean the schemas are semantically
/// equivalent, and it is not evidence of JSON Schema similarity.
/// </remarks>
public sealed class FakeSimilarityComparer : ISimilarityComparer
{
    /// <inheritdoc />
    public SimilarityResult Compare(Fingerprint left, Fingerprint right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left is not FakeFingerprintValue leftValue || right is not FakeFingerprintValue rightValue)
        {
            return SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints);
        }

        decimal score = string.Equals(leftValue.Token, rightValue.Token, StringComparison.Ordinal)
            ? SimilarityResult.MaximumScore
            : SimilarityResult.MinimumScore;

        return SimilarityResult.Success(score);
    }
}
