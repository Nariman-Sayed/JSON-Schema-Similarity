namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// The base exception for the Blaze canonicalize wrapper. All typed failures
/// of the wrapper derive from this exception, so callers can catch the wrapper
/// failures with one catch clause.
/// </summary>
public abstract class BlazeException : Exception
{
    protected BlazeException(string message)
        : base(message)
    {
    }

    protected BlazeException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
