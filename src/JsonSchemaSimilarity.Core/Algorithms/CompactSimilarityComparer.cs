using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Algorithms;

/// <summary>
/// Compares two <see cref="CompactFingerprint"/> values with the unbiased
/// four-bit MinHash estimator from COMPACT_FINGERPRINT_SPEC.md.
/// </summary>
/// <remarks>
/// Equal exact prefixes return 100. Any other pair is capped below 100, so a
/// score of 100 can only come from identical canonical JSON bytes.
/// </remarks>
public sealed class CompactSimilarityComparer : ISimilarityComparer
{
    private const double Base = 1.0 / 16.0;

    /// <inheritdoc />
    public SimilarityResult Compare(Fingerprint left, Fingerprint right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left is not CompactFingerprint leftValue || right is not CompactFingerprint rightValue)
        {
            return SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints);
        }

        if (string.Equals(leftValue.ExactPrefix, rightValue.ExactPrefix, StringComparison.Ordinal))
        {
            return SimilarityResult.Success(SimilarityResult.MaximumScore);
        }

        if (leftValue.Signature.Length != CompactFingerprint.SignatureBytes ||
            rightValue.Signature.Length != CompactFingerprint.SignatureBytes)
        {
            return SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints);
        }

        int matches = 0;
        for (int index = 0; index < CompactFingerprint.SlotCount; index++)
        {
            if (ReadSlot(leftValue.Signature, index) == ReadSlot(rightValue.Signature, index))
            {
                matches++;
            }
        }

        double matchRate = (double)matches / CompactFingerprint.SlotCount;
        double estimate = (matchRate - Base) / (1.0 - Base);
        double clamped = Math.Clamp(estimate, 0.0, 0.999);
        decimal score = (decimal)clamped * SimilarityResult.MaximumScore;

        return SimilarityResult.Success(score);
    }

    private static int ReadSlot(byte[] signature, int index)
    {
        byte value = signature[index / 2];
        return (index & 1) == 0 ? value & 0x0F : (value >> 4) & 0x0F;
    }
}
