using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Algorithms;

/// <summary>
/// Compares the MinHash signatures produced by <see cref="MinHashFingerprinter"/>.
/// </summary>
/// <remarks>
/// The score is the percentage of signature positions that hold the same value.
/// It is a provisional software metric for the registered MinHash example, not a
/// research result and not a claim about JSON Schema similarity. The record's
/// default equality compares the underlying arrays by reference, so positions
/// are compared element by element here.
/// </remarks>
public sealed class MinHashSimilarityComparer : ISimilarityComparer
{
    /// <inheritdoc />
    public SimilarityResult Compare(Fingerprint left, Fingerprint right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left is not MinHashFingerprint leftValue || right is not MinHashFingerprint rightValue)
        {
            return SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints);
        }

        int[] leftHashes = leftValue.HashValues ?? [];
        int[] rightHashes = rightValue.HashValues ?? [];

        if (leftHashes.Length == 0 ||
            rightHashes.Length == 0 ||
            leftHashes.Length != rightHashes.Length)
        {
            return SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints);
        }

        int equalPositions = 0;
        for (int i = 0; i < leftHashes.Length; i++)
        {
            if (leftHashes[i] == rightHashes[i])
            {
                equalPositions++;
            }
        }

        decimal score = SimilarityResult.MaximumScore * equalPositions / leftHashes.Length;
        return SimilarityResult.Success(score);
    }
}
