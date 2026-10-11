namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// A provisional classification of how similar two inputs are.
/// </summary>
/// <remarks>
/// PROVISIONAL: whether similarity is expressed as a score, a classification, or
/// a richer structure is undecided, and no score scale is assumed (see
/// docs/contracts.md). A classification is used for Day 3 because it avoids
/// committing to a numeric scale or implying that a score has scientific meaning.
///
/// These values carry no scientific meaning. They only describe the deterministic
/// rule of the current implementation.
/// </remarks>
public enum SimilarityClassification
{
    /// <summary>Default value; not produced by a completed operation.</summary>
    Unknown = 0,

    /// <summary>The two inputs were found to be the same under the implementation's documented rule.</summary>
    Same = 1,

    /// <summary>The two inputs were found to be different under the implementation's documented rule.</summary>
    Different = 2
}
