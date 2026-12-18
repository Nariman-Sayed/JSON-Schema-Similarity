namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Runs the Blaze canonicalize executable for one schema.
/// </summary>
public interface IProcessRunner
{
    /// <summary>
    /// Runs the executable configured in <paramref name="options"/> for the
    /// supplied schema text.
    /// </summary>
    /// <param name="schemaJson">The schema text handed to the tool.</param>
    /// <param name="options">The options holding the executable path, argument template, and timeout.</param>
    /// <returns>The exit code with the captured standard output and standard error.</returns>
    /// <exception cref="BlazeNotFoundException">Thrown when the executable is not configured or not found.</exception>
    /// <exception cref="BlazeTimeoutException">Thrown when the process does not finish within the configured timeout.</exception>
    ProcessRunResult Run(string schemaJson, BlazeCanonicalizerOptions options);
}

/// <summary>
/// The captured outcome of one process run.
/// </summary>
/// <param name="ExitCode">The exit code of the process.</param>
/// <param name="StandardOutput">The captured standard output.</param>
/// <param name="StandardError">The captured standard error.</param>
public sealed record ProcessRunResult(int ExitCode, string StandardOutput, string StandardError);
