namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// Categories of failure that a similarity operation can report.
/// </summary>
/// <remarks>
/// PROVISIONAL: the exact error types and HTTP status mappings will be decided
/// during implementation (see docs/contracts.md). Whether the operation receives
/// fingerprints from the same algorithm or version, and how incompatible
/// representations are handled, remains a research-integration question.
/// </remarks>
public enum SimilarityError
{
    /// <summary>The two fingerprints do not share a comparable representation.</summary>
    IncompatibleFingerprints
}
