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
/// <param name="ShowUsage">When false the message is printed alone.</param>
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

    private static readonly HashSet<string> KnownOptions = new(StringComparer.Ordinal)
    {
        "--input",
        "--algorithm",
        "--granularity",
        "--canonicalize",
        "--blaze-path",
        "--threshold",
        "--output",
        "--no-embed-schemas",
        "--repo-commit",
        "--blaze-commit",
    };

    public static CliParseResult Parse(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        for (int index = 0; index < args.Length; index++)
        {
            string arg = args[index];
            if (!KnownOptions.Contains(arg))
            {
                return CliParseResult.Fail($"unknown option '{arg}'");
            }

            if (arg == "--no-embed-schemas")
            {
                values[arg] = string.Empty;
                continue;
            }

            if (index + 1 >= args.Length)
            {
                return CliParseResult.Fail($"option '{arg}' needs a value");
            }

            values[arg] = args[++index];
        }

        string? Read(string option) => values.TryGetValue(option, out string? value) ? value : null;

        string? input = Read("--input");
        string? algorithm = Read("--algorithm");
        string? granularity = Read("--granularity") ?? "whole";
        string? canonicalizeText = Read("--canonicalize");
        string? blazePath = Read("--blaze-path");
        string? thresholdText = Read("--threshold");
        string? output = Read("--output");
        string? repoCommit = Read("--repo-commit");
        string? blazeCommit = Read("--blaze-commit");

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

        if (granularity is not ("whole" or "node"))
        {
            return CliParseResult.Fail("granularity must be 'whole' or 'node'");
        }

        bool canonicalize = false;
        if (canonicalizeText is not null)
        {
            if (canonicalizeText == "off")
            {
                canonicalize = false;
            }
            else if (canonicalizeText == "on")
            {
                canonicalize = true;
            }
            else
            {
                return CliParseResult.Fail("canonicalize must be 'on' or 'off'");
            }
        }

        if (blazePath is not null && string.IsNullOrWhiteSpace(blazePath))
        {
            return CliParseResult.Fail("'--blaze-path' needs a file path");
        }

        int threshold = 80;
        if (thresholdText is not null &&
            (!int.TryParse(thresholdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out threshold) ||
             threshold is < 0 or > 100))
        {
            return CliParseResult.Fail("threshold must be a whole number from 0 to 100");
        }

        if (granularity == "node" && !canonicalize)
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
            Granularity = granularity,
            Canonicalize = canonicalize,
            BlazePath = blazePath,
            Threshold = threshold,
            OutputPath = output ?? "pairs.json",
            NoEmbedSchemas = values.ContainsKey("--no-embed-schemas"),
            RepoCommit = repoCommit,
            BlazeCommit = blazeCommit,
        });
    }
}
