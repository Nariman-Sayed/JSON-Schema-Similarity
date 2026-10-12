namespace JsonSchemaSimilarity.Core.Contracts;

/// <summary>
/// The application-facing representation of a JSON Schema that is supplied to
/// fingerprinting and similarity operations.
/// </summary>
/// <remarks>
/// PROVISIONAL: the final schema input representation is undecided (see
/// docs/contracts.md). For now the schema is carried as raw JSON text, which is
/// the smallest reversible placeholder: it does not commit to a JSON object model
/// and it preserves the original source text.
///
/// Input responsibility boundary: constructing this type does NOT parse the text,
/// does NOT validate JSON syntax, and does NOT perform JSON Schema validation.
/// These are three distinct concerns:
/// <list type="number">
/// <item>Empty or whitespace-only input, which the operations report as a
/// <see cref="SchemaInputError.EmptyInput"/> failure.</item>
/// <item>Invalid JSON syntax, which is the responsibility of the input boundary
/// (for example, an HTTP request handler) that supplies the document.</item>
/// <item>A syntactically valid JSON document that is not a valid JSON Schema
/// under the relevant specification, which is out of scope for these operations.</item>
/// </list>
/// The Core library can therefore be used independently of HTTP, and callers that
/// require syntactically valid JSON must validate it before constructing this
/// type. Successful construction must not be read as proof of JSON validity.
/// </remarks>
public sealed class JsonSchemaDocument
{
    /// <summary>
    /// Creates a document from raw JSON text.
    /// </summary>
    /// <param name="rawJson">
    /// The schema source text, stored as-is without parsing or validation. A null
    /// value is a programming error; empty or blank text is allowed and is
    /// reported as an <see cref="SchemaInputError.EmptyInput"/> failure by the
    /// operations.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="rawJson"/> is null.</exception>
    public JsonSchemaDocument(string rawJson)
    {
        RawJson = rawJson ?? throw new ArgumentNullException(nameof(rawJson));
    }

    /// <summary>
    /// Gets the raw JSON text supplied for this schema. The text is not validated.
    /// </summary>
    public string RawJson { get; }
}
