using JsonSchemaSimilarity.Blaze;

namespace JsonSchemaSimilarity.Blaze.Tests.Fakes;

/// <summary>
/// A fake process runner for unit tests. It records each call and returns the
/// configured outcome instead of starting a process.
/// </summary>
public sealed class FakeProcessRunner : IProcessRunner
{
    public int ExitCode { get; set; }

    public string StandardOutput { get; set; } = string.Empty;

    public string StandardError { get; set; } = string.Empty;

    public Exception? ExceptionToThrow { get; set; }

    public List<(string SchemaJson, BlazeCanonicalizerOptions Options)> Calls { get; } = new();

    public ProcessRunResult Run(string schemaJson, BlazeCanonicalizerOptions options)
    {
        Calls.Add((schemaJson, options));

        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        return new ProcessRunResult(ExitCode, StandardOutput, StandardError);
    }
}
