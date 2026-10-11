using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Fakes;

/// <summary>
/// A deterministic test double for <see cref="ISimilarity"/>.
/// </summary>
/// <remarks>
/// This is NOT a research algorithm and its output has no scientific meaning. It
/// exists only to exercise the application workflow (see docs/contracts.md,
/// section 4).
///
/// Behaviour:
/// - If either input is blank or whitespace-only, it returns a failure with
///   <see cref="SchemaInputError.InvalidSchema"/>.
/// - Otherwise it compares the raw JSON text ordinally: equal text yields
///   <see cref="SimilarityClassification.Same"/>, different text yields
///   <see cref="SimilarityClassification.Different"/>.
///
/// "Same" here means the raw text matched exactly. It does NOT mean the schemas
/// are semantically equivalent, and it is not evidence of JSON Schema similarity.
/// </remarks>
public sealed class FakeSimilarity : ISimilarity
{
    /// <inheritdoc />
    public SimilarityResult Compare(JsonSchemaDocument left, JsonSchemaDocument right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (string.IsNullOrWhiteSpace(left.RawJson) || string.IsNullOrWhiteSpace(right.RawJson))
        {
            return SimilarityResult.Failure(SchemaInputError.InvalidSchema);
        }

        SimilarityClassification classification =
            string.Equals(left.RawJson, right.RawJson, StringComparison.Ordinal)
                ? SimilarityClassification.Same
                : SimilarityClassification.Different;

        return SimilarityResult.Success(classification);
    }
}
