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
public abstract record Fingerprint;
