namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Thrown when the canonicalize executable is not configured in the options or
/// was not found at the configured path.
/// </summary>
public sealed class BlazeNotFoundException : BlazeException
{
    public BlazeNotFoundException()
        : base("The Blaze canonicalize executable path is not configured. Set ExecutablePath in BlazeCanonicalizerOptions.")
    {
    }

    public BlazeNotFoundException(string executablePath)
        : base($"The Blaze canonicalize executable was not found: \"{executablePath}\".")
    {
        ExecutablePath = executablePath;
    }

    /// <summary>Gets the configured path, or null when no path was configured.</summary>
    public string? ExecutablePath { get; }
}
