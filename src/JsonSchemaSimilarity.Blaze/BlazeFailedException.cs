namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Thrown when the canonicalize process exits with a non-zero exit code.
/// </summary>
public sealed class BlazeFailedException : BlazeException
{
    public BlazeFailedException(int exitCode, string standardError)
        : base($"The Blaze canonicalize process failed with exit code {exitCode}. Standard error: {standardError}")
    {
        ExitCode = exitCode;
        StandardError = standardError;
    }

    /// <summary>Gets the exit code of the process.</summary>
    public int ExitCode { get; }

    /// <summary>Gets the captured standard error.</summary>
    public string StandardError { get; }
}
