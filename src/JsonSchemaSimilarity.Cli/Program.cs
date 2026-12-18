namespace JsonSchemaSimilarity.Cli;

public static class Program
{
    public const int ExitSuccess = 0;
    public const int ExitUsageError = 2;

    public static int Main(string[] args)
    {
        return Run(args);
    }

    // Parses the arguments, runs the pipeline once, and returns the process
    // exit code: 0 when the run completes (even with file failures) and 2 for
    // bad arguments, an unknown algorithm, or an unsupported option value.
    // Public so the test project can run the CLI in process against temp
    // folders.
    public static int Run(string[] args)
    {
        CliParseResult parseResult = CliOptionsParser.Parse(args);
        if (parseResult.Error is not null)
        {
            return ReportUsageError(parseResult.Error);
        }

        CliOptions options = parseResult.Options!;

        if (!Directory.Exists(options.InputFolder))
        {
            return ReportUsageError(new CliParseError($"input folder not found: {options.InputFolder}", ShowUsage: true));
        }

        if (!AlgorithmCatalog.Default.TryResolve(options.Algorithm, out AlgorithmEntry algorithm))
        {
            return ReportUsageError(new CliParseError($"unknown algorithm '{options.Algorithm}'", ShowUsage: true));
        }

        new FolderPipeline().Run(options, algorithm);
        return ExitSuccess;
    }

    private static int ReportUsageError(CliParseError error)
    {
        Console.Error.WriteLine(error.Message);
        if (error.ShowUsage)
        {
            Console.Error.WriteLine(CliOptionsParser.UsageText);
        }

        return ExitUsageError;
    }
}
