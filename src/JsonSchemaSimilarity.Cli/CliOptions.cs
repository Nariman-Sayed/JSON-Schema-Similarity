using System.Globalization;

namespace JsonSchemaSimilarity.Cli;

/// <summary>
/// The parsed command line for one folder pipeline run. Arguments are parsed
/// by hand so the CLI needs no additional packages.
/// </summary>
public sealed class CliOptions
{
    public required string InputFolder { get; init; }

    public required string Algorithm { get; init; }

    /// <summary>"whole" or "node".</summary>
    public string Granularity { get; init; } = "whole";

    /// <summary>When true, the schema text is canonicalized with Blaze first.</summary>
    public bool Canonicalize { get; init; }

    /// <summary>
    /// Path of the Blaze canonicalize executable when <see cref="Canonicalize"/>
    /// is true. Null falls back to the JSS_BLAZE_PATH environment variable.
    /// </summary>
    public string? BlazePath { get; init; }

    public int Threshold { get; init; } = 80;

    public string OutputPath { get; init; } = "pairs.json";

    public bool NoEmbedSchemas { get; init; }

    public string? RepoCommit { get; init; }

    public string? BlazeCommit { get; init; }
}

/// <summary>A command line problem reported to the user on stderr.</summary>
/// <param name="Message">The message to print.</param>
/// <param name="ShowUsage">
/// When false the message is printed alone. This is used for the
/// "not available yet" notices, which must appear without extra text.
/// </param>
public sealed record CliParseError(string Message, bool ShowUsage);

public sealed class CliParseResult
{
    private CliParseResult(CliOptions? options, CliParseError? error)
    {
        Options = options;
        Error = error;
    }

    public CliOptions? Options { get; }

    public CliParseError? Error { get; }

    public static CliParseResult Ok(CliOptions options) => new(options, null);

    public static CliParseResult Fail(string message, bool showUsage = true) =>
        new(null, new CliParseError(message, showUsage));
}

public static class CliOptionsParser
{
    public const string UsageText =
        "usage: jss --input <folder> --algorithm <name> [--granularity whole|node] [--canonicalize on|off] " +
        "[--blaze-path <file>] [--threshold <0-100>] [--output <file>] [--no-embed-schemas] " +
        "[--repo-commit <text>] [--blaze-commit <text>]";

    public const string BlazePathEnvironmentVariable = "JSS_BLAZE_PATH";

    public static CliParseResult Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        string? input = null;
        string? algorithm = null;
        string? granularity = null;
        bool canonicalize = false;
        string? blazePath = null;
        int? threshold = null;
        string? output = null;
        bool noEmbedSchemas = false;
        string? repoCommit = null;
        string? blazeCommit = null;

        int index = 0;

        string? TakeValue()
        {
            if (index + 1 >= args.Length)
            {
                return null;
            }

            string value = args[index + 1];
            index += 2;
            return value;
        }

        while (index < args.Length)
        {
            string arg = args[index];
            switch (arg)
            {
                case "--input":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--input' needs a value");
                    }

                    input = value;
                    break;
                }

                case "--algorithm":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--algorithm' needs a value");
                    }

                    algorithm = value;
                    break;
                }

                case "--granularity":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--granularity' needs a value");
                    }

                    if (string.Equals(value, "whole", StringComparison.Ordinal))
                    {
                        granularity = "whole";
                    }
                    else if (string.Equals(value, "node", StringComparison.Ordinal))
                    {
                        granularity = "node";
                    }
                    else
                    {
                        return CliParseResult.Fail("granularity must be 'whole' or 'node'");
                    }

                    break;
                }

                case "--canonicalize":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--canonicalize' needs a value");
                    }

                    if (string.Equals(value, "off", StringComparison.Ordinal))
                    {
                        canonicalize = false;
                    }
                    else if (string.Equals(value, "on", StringComparison.Ordinal))
                    {
                        canonicalize = true;
                    }
                    else
                    {
                        return CliParseResult.Fail("canonicalize must be 'on' or 'off'");
                    }

                    break;
                }

                case "--blaze-path":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--blaze-path' needs a value");
                    }

                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return CliParseResult.Fail("'--blaze-path' needs a file path");
                    }

                    blazePath = value;
                    break;
                }

                case "--threshold":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--threshold' needs a value");
                    }

                    if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) ||
                        parsed < 0 ||
                        parsed > 100)
                    {
                        return CliParseResult.Fail("threshold must be a whole number from 0 to 100");
                    }

                    threshold = parsed;
                    break;
                }

                case "--output":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--output' needs a value");
                    }

                    output = value;
                    break;
                }

                case "--no-embed-schemas":
                    noEmbedSchemas = true;
                    index++;
                    break;

                case "--repo-commit":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--repo-commit' needs a value");
                    }

                    repoCommit = value;
                    break;
                }

                case "--blaze-commit":
                {
                    string? value = TakeValue();
                    if (value is null)
                    {
                        return CliParseResult.Fail("option '--blaze-commit' needs a value");
                    }

                    blazeCommit = value;
                    break;
                }

                default:
                    return CliParseResult.Fail($"unknown option '{arg}'");
            }
        }

        if (input is null)
        {
            return CliParseResult.Fail("missing required option '--input'");
        }

        if (string.IsNullOrWhiteSpace(input))
        {
            return CliParseResult.Fail("'--input' needs a folder path");
        }

        if (algorithm is null)
        {
            return CliParseResult.Fail("missing required option '--algorithm'");
        }

        if (string.IsNullOrWhiteSpace(algorithm))
        {
            return CliParseResult.Fail("'--algorithm' needs a name");
        }

        if (output is not null && string.IsNullOrWhiteSpace(output))
        {
            return CliParseResult.Fail("'--output' needs a file path");
        }

        string effectiveGranularity = granularity ?? "whole";
        if (string.Equals(effectiveGranularity, "node", StringComparison.Ordinal) && !canonicalize)
        {
            return CliParseResult.Fail("granularity 'node' needs '--canonicalize on'");
        }

        if (canonicalize)
        {
            blazePath ??= Environment.GetEnvironmentVariable(BlazePathEnvironmentVariable);
            if (string.IsNullOrWhiteSpace(blazePath))
            {
                return CliParseResult.Fail(
                    $"canonicalize 'on' needs '--blaze-path' or {BlazePathEnvironmentVariable}");
            }
        }

        return CliParseResult.Ok(new CliOptions
        {
            InputFolder = input,
            Algorithm = algorithm,
            Granularity = effectiveGranularity,
            Canonicalize = canonicalize,
            BlazePath = blazePath,
            Threshold = threshold ?? 80,
            OutputPath = output ?? "pairs.json",
            NoEmbedSchemas = noEmbedSchemas,
            RepoCommit = repoCommit,
            BlazeCommit = blazeCommit,
        });
    }
}
