namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Thrown when the canonicalize process does not finish within the configured
/// timeout. The process is killed before this exception is thrown.
/// </summary>
public sealed class BlazeTimeoutException : BlazeException
{
    public BlazeTimeoutException(TimeSpan timeout)
        : base($"The Blaze canonicalize process did not finish within the configured timeout of {timeout.TotalSeconds} seconds.")
    {
        Timeout = timeout;
    }

    /// <summary>Gets the configured timeout.</summary>
    public TimeSpan Timeout { get; }
}
