using System.Diagnostics;

namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// The real process runner. It writes the schema text to a temporary file,
/// starts the executable, captures standard output and standard error, applies
/// the timeout, kills the process on timeout, and deletes the temporary file
/// afterwards.
/// </summary>
public sealed class ProcessRunner : IProcessRunner
{
    public ProcessRunResult Run(string schemaJson, BlazeCanonicalizerOptions options)
    {
        ArgumentNullException.ThrowIfNull(schemaJson);
        ArgumentNullException.ThrowIfNull(options);

        string executablePath = options.ExecutablePath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new BlazeNotFoundException();
        }

        if (options.Timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(options),
                options.Timeout,
                "The timeout must be greater than zero.");
        }

        if (!File.Exists(executablePath))
        {
            throw new BlazeNotFoundException(executablePath);
        }

        string schemaFile = Path.Combine(Path.GetTempPath(), $"blaze-canonicalize-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(schemaFile, schemaJson);
            string arguments = BuildArguments(options.Arguments, schemaFile);

            var startInfo = new ProcessStartInfo(executablePath, arguments)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            using var process = new Process { StartInfo = startInfo };
            process.Start();

            Task<string> standardOutput = process.StandardOutput.ReadToEndAsync();
            Task<string> standardError = process.StandardError.ReadToEndAsync();

            if (!process.WaitForExit(options.Timeout))
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
                throw new BlazeTimeoutException(options.Timeout);
            }

            return new ProcessRunResult(
                process.ExitCode,
                standardOutput.GetAwaiter().GetResult(),
                standardError.GetAwaiter().GetResult());
        }
        finally
        {
            TryDelete(schemaFile);
        }
    }

    private static string BuildArguments(string? template, string schemaFile)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return Quote(schemaFile);
        }

        return template.Replace(BlazeCanonicalizerOptions.InputPlaceholder, Quote(schemaFile));
    }

    private static string Quote(string path) => $"\"{path}\"";

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
