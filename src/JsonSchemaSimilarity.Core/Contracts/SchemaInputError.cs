namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// Categories of failure that a fingerprinting operation can report for its
/// schema input.
/// </summary>
/// <remarks>
/// PROVISIONAL: the exact error types, domain-level failure categories, and HTTP
/// status mappings will be decided during implementation (see docs/contracts.md).
/// Research-specific failure cases must be revisited when the algorithm
/// contracts become clearer.
///
/// These categories describe input problems only. They do NOT describe JSON
/// syntax errors or JSON Schema validity: the Core operations do not parse or
/// validate JSON, and rejecting malformed JSON does not guarantee that a document
/// is a valid JSON Schema.
/// </remarks>
public enum SchemaInputError
{
    /// <summary>The supplied schema text was empty or whitespace-only.</summary>
    EmptyInput
}
