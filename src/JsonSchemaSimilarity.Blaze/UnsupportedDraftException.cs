namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Thrown when the $schema member of the input is missing, is not a string, or
/// declares a draft that is not in the supported list.
/// </summary>
public sealed class UnsupportedDraftException : BlazeException
{
    public UnsupportedDraftException(string? detectedSchema, IReadOnlyList<string> supportedDrafts)
        : base(BuildMessage(detectedSchema, supportedDrafts))
    {
        DetectedSchema = detectedSchema;
        SupportedDrafts = supportedDrafts ?? Array.Empty<string>();
    }

    /// <summary>
    /// Gets the detected $schema value, or null when the member is missing or
    /// not a string.
    /// </summary>
    public string? DetectedSchema { get; }

    /// <summary>Gets the supported draft values from the options.</summary>
    public IReadOnlyList<string> SupportedDrafts { get; }

    private static string BuildMessage(string? detectedSchema, IReadOnlyList<string> supportedDrafts)
    {
        string supported = supportedDrafts is { Count: > 0 }
            ? string.Join(", ", supportedDrafts)
            : "(none)";

        if (detectedSchema is null)
        {
            return "The schema does not declare a $schema member, or the member is not a string. "
                + $"Supported drafts: {supported}.";
        }

        return $"The detected $schema \"{detectedSchema}\" is not supported. Supported drafts: {supported}.";
    }
}
