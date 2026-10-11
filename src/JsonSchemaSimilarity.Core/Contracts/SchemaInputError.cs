namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// Categories of failure that an operation can report for its schema input.
/// </summary>
/// <remarks>
/// PROVISIONAL: the exact error types, domain-level failure categories, and HTTP
/// status mappings will be decided during implementation (see docs/contracts.md).
/// Research-specific failure cases must be revisited when the algorithm
/// contracts become clearer.
/// </remarks>
public enum SchemaInputError
{
    /// <summary>The supplied schema text was empty or blank and could not be processed.</summary>
    InvalidSchema
}
