namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// Base type for the opaque value produced by fingerprinting.
/// </summary>
/// <remarks>
/// PROVISIONAL: the final fingerprint representation is undecided (see
/// docs/contracts.md). Each implementation defines its own concrete fingerprint
/// type by deriving from this type, so the contract itself does not commit to a
/// representation such as a string, a structured value, or a graph.
///
/// A fingerprint is opaque to application code. It must NOT be treated as a
/// canonical JSON Schema, and matching fingerprints must NOT be taken as proof of
/// semantic equivalence unless research establishes that property.
/// </remarks>
public abstract record Fingerprint
{
    /// <summary>
    /// Gets a stable textual representation of this fingerprint for external
    /// consumers, such as an HTTP response.
    /// </summary>
    /// <remarks>
    /// PROVISIONAL: the format is defined by each implementation and is not a
    /// fixed wire format yet. This member exists so that external consumers can
    /// display or transmit a fingerprint through the contract, without any layer
    /// depending on a concrete fingerprint type. A fingerprint is not required to
    /// store its internal state as text; an implementation may hold a different
    /// structure and produce this representation only when one is needed.
    ///
    /// The representation is informational. Equality, grouping, and similarity
    /// must use the fingerprint value itself, not its representation.
    /// </remarks>
    public abstract string Representation { get; }
}
