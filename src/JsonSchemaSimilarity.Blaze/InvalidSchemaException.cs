namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Thrown when the schema text is not valid JSON, or is valid JSON whose root
/// is not a JSON object.
/// </summary>
public sealed class InvalidSchemaException : BlazeException
{
    public InvalidSchemaException(string message, Exception? innerException = null)
        : base(message, innerException!)
    {
    }
}
