namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The application-facing representation of a JSON Schema that is supplied to
/// fingerprinting and similarity operations.
/// </summary>
/// <remarks>
/// PROVISIONAL: the final schema input representation is undecided (see
/// docs/contracts.md). For Day 3 the schema is carried as raw JSON text, which is
/// the smallest reversible placeholder: it does not commit to a JSON object model
/// and it preserves the original source text.
///
/// Constructing this type does NOT validate JSON syntax and does NOT perform
/// JSON Schema validation. Those are separate responsibilities and are not part
/// of the algorithm contracts.
/// </remarks>
public sealed class JsonSchemaDocument
{
    /// <summary>
    /// Creates a document from raw JSON text.
    /// </summary>
    /// <param name="rawJson">
    /// The schema source text, stored as-is. A null value is a programming error;
    /// empty or blank text is allowed and is reported as an invalid-input failure
    /// by the operations.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="rawJson"/> is null.</exception>
    public JsonSchemaDocument(string rawJson)
    {
        RawJson = rawJson ?? throw new ArgumentNullException(nameof(rawJson));
    }

    /// <summary>
    /// Gets the raw JSON text supplied for this schema.
    /// </summary>
    public string RawJson { get; }
}
