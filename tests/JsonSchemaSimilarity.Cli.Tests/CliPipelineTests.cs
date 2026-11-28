using System.Text;
using System.Text.Json;
using JsonSchemaSimilarity.Cli;

namespace JsonSchemaSimilarity.Cli.Tests;

// The tests run the CLI in process through Program.Run so that exit codes,
// stderr output, and report files can be checked against temporary folders.
// All tests live in one class because the console redirection in RunCli is
// process global and xunit runs the tests of a class sequentially.
public class CliPipelineTests
{
    private const string SchemaTextA =
        """{"type":"object","properties":{"name":{"type":"string"},"age":{"type":"integer"}},"required":["name"]}""";

    private const string SchemaTextOther =
        """{"type":"object","properties":{"price":{"type":"number"}}}""";

    [Fact]
    public void Run_TwoRunsOnSameInput_ProduceByteIdenticalOutput()
    {
        using var folders = new TempFolders();
        string input = folders.Create("identical");
        string output = folders.Create("identical-out");
        WriteFile(input, "person-a.json", SchemaTextA);
        WriteFile(input, "person-b.json", SchemaTextA);
        WriteFile(input, "product.json", SchemaTextOther);
        string first = Path.Combine(output, "first.json");
        string second = Path.Combine(output, "second.json");

        (int firstExit, _, string firstError) = RunCli("--input", input, "--algorithm", "minhash", "--output", first);
        (int secondExit, _, string secondError) = RunCli("--input", input, "--algorithm", "minhash", "--output", second);

        Assert.Equal(0, firstExit);
        Assert.Equal(0, secondExit);
        Assert.Equal(File.ReadAllBytes(first), File.ReadAllBytes(second));
        // The timing line goes to stderr only, never into the report.
        Assert.Contains("ms", firstError, StringComparison.Ordinal);
        Assert.Equal(File.ReadAllText(first), File.ReadAllText(second));
    }

    [Fact]
    public void Run_ReportShapeAndRunFields_MatchTheDocumentedFormat()
    {
        using var folders = new TempFolders();
        string input = folders.Create("shape");
        string output = folders.Create("shape-out");
        WriteFile(input, "a.json", SchemaTextA);
        WriteFile(input, Path.Combine("sub", "b.json"), SchemaTextA);
        string report = Path.Combine(output, "pairs.json");

        (int exitCode, _, _) = RunCli(
            "--input", input,
            "--algorithm", "minhash",
            "--granularity", "whole",
            "--canonicalize", "off",
            "--repo-commit", "repo-abc",
            "--blaze-commit", "blaze-def",
            "--output", report);

        Assert.Equal(0, exitCode);

        string reportText = File.ReadAllText(report);
        Assert.DoesNotContain('\r', reportText); // LF line endings only

        JsonElement root = ReadReport(report);
        Assert.Equal(1, root.GetProperty("formatVersion").GetInt32());

        JsonElement run = root.GetProperty("run");
        Assert.Equal("minhash", run.GetProperty("algorithm").GetString());
        Assert.Equal("whole", run.GetProperty("granularity").GetString());
        Assert.False(run.GetProperty("canonicalize").GetBoolean());
        Assert.Equal(80, run.GetProperty("threshold").GetInt32());
        Assert.Equal(new DirectoryInfo(input).Name, run.GetProperty("inputFolder").GetString());
        Assert.Equal(2, run.GetProperty("fileCount").GetInt32());
        Assert.Equal(2, run.GetProperty("fingerprintedCount").GetInt32());
        Assert.Equal(0, run.GetProperty("failedCount").GetInt32());
        Assert.Equal(1, run.GetProperty("comparedPairs").GetInt32());
        Assert.Equal(0, run.GetProperty("incomparablePairs").GetInt32());
        Assert.Equal("repo-abc", run.GetProperty("repoCommit").GetString());
        Assert.Equal("blaze-def", run.GetProperty("blazeCommit").GetString());

        JsonElement schemas = root.GetProperty("schemas");
        Assert.Equal(2, schemas.GetArrayLength());
        Assert.Equal("a.json", schemas[0].GetProperty("id").GetString());
        Assert.Equal("sub/b.json", schemas[1].GetProperty("id").GetString());
        Assert.True(schemas[0].GetProperty("fingerprintLength").GetInt32() > 0);
        Assert.Equal(
            schemas[0].GetProperty("fingerprintLength").GetInt32(),
            schemas[1].GetProperty("fingerprintLength").GetInt32());

        JsonElement pair = root.GetProperty("pairs")[0];
        Assert.Equal("a.json", pair.GetProperty("left").GetString());
        Assert.Equal("sub/b.json", pair.GetProperty("right").GetString());
        Assert.Equal(100m, pair.GetProperty("score").GetDecimal());
    }

    [Fact]
    public void Run_ReportWithoutCommitOptions_WritesNullCommitFields()
    {
        using var folders = new TempFolders();
        string input = folders.Create("null-commits");
        string output = folders.Create("null-commits-out");
        WriteFile(input, "a.json", SchemaTextA);
        string report = Path.Combine(output, "pairs.json");

        (int exitCode, _, _) = RunCli("--input", input, "--algorithm", "fake", "--output", report);

        Assert.Equal(0, exitCode);
        JsonElement root = ReadReport(report);
        JsonElement run = root.GetProperty("run");
        Assert.Equal(JsonValueKind.Null, run.GetProperty("repoCommit").ValueKind);
        Assert.Equal(JsonValueKind.Null, run.GetProperty("blazeCommit").ValueKind);
    }

    [Fact]
    public void Run_BrokenAndEmptyFiles_AppearInFailuresAndTheRunContinues()
    {
        using var folders = new TempFolders();
        string input = folders.Create("failures");
        string output = folders.Create("failures-out");
        WriteFile(input, "good.json", SchemaTextA);
        WriteFile(input, "broken.json", "{ not json");
        WriteFile(input, "empty.json", "");
        WriteFile(input, "whitespace.json", "   ");
        string report = Path.Combine(output, "pairs.json");

        (int exitCode, _, _) = RunCli("--input", input, "--algorithm", "minhash", "--output", report);

        Assert.Equal(0, exitCode);

        JsonElement root = ReadReport(report);
        JsonElement run = root.GetProperty("run");
        Assert.Equal(4, run.GetProperty("fileCount").GetInt32());
        Assert.Equal(1, run.GetProperty("fingerprintedCount").GetInt32());
        Assert.Equal(3, run.GetProperty("failedCount").GetInt32());
        Assert.Equal(0, run.GetProperty("comparedPairs").GetInt32());
        Assert.Equal(0, run.GetProperty("incomparablePairs").GetInt32());

        var reasons = new Dictionary<string, string>();
        foreach (JsonElement failure in root.GetProperty("failures").EnumerateArray())
        {
            reasons[failure.GetProperty("id").GetString()!] = failure.GetProperty("reason").GetString()!;
        }

        Assert.Equal(3, reasons.Count);
        // The current MinHash fingerprinter maps bad JSON to the EmptyInput
        // error, so broken, empty, and whitespace-only files share that reason.
        Assert.Equal("fingerprinting failed: EmptyInput", reasons["broken.json"]);
        Assert.Equal("fingerprinting failed: EmptyInput", reasons["empty.json"]);
        Assert.Equal("fingerprinting failed: EmptyInput", reasons["whitespace.json"]);

        Assert.Empty(root.GetProperty("pairs").EnumerateArray());
    }

    [Fact]
    public void Run_Threshold_KeepsOnlyPairsAtOrAboveTheThreshold()
    {
        using var folders = new TempFolders();
        string input = folders.Create("threshold");
        string output = folders.Create("threshold-out");
        WriteFile(input, "a.json", SchemaTextA);
        WriteFile(input, "a-copy.json", SchemaTextA);
        WriteFile(input, "other.json", SchemaTextOther);
        string lowReport = Path.Combine(output, "low.json");
        string highReport = Path.Combine(output, "high.json");

        (int lowExit, _, _) = RunCli("--input", input, "--algorithm", "fake", "--threshold", "0", "--output", lowReport);
        (int highExit, _, _) = RunCli("--input", input, "--algorithm", "fake", "--threshold", "80", "--output", highReport);

        Assert.Equal(0, lowExit);
        Assert.Equal(0, highExit);

        JsonElement lowRoot = ReadReport(lowReport);
        Assert.Equal(3, lowRoot.GetProperty("run").GetProperty("comparedPairs").GetInt32());
        Assert.Equal(3, lowRoot.GetProperty("pairs").GetArrayLength());

        JsonElement highPairs = ReadReport(highReport).GetProperty("pairs");
        Assert.Equal(1, highPairs.GetArrayLength());
        Assert.Equal("a-copy.json", highPairs[0].GetProperty("left").GetString());
        Assert.Equal("a.json", highPairs[0].GetProperty("right").GetString());
        Assert.Equal(100m, highPairs[0].GetProperty("score").GetDecimal());
    }

    [Fact]
    public void Run_Pairs_AreSortedByScoreThenLeftThenRight()
    {
        using var folders = new TempFolders();
        string input = folders.Create("ordering");
        string output = folders.Create("ordering-out");
        WriteFile(input, "x.json", SchemaTextA);
        WriteFile(input, "x-copy.json", SchemaTextA);
        WriteFile(input, "y.json", SchemaTextOther);
        string report = Path.Combine(output, "pairs.json");

        (int exitCode, _, _) = RunCli("--input", input, "--algorithm", "fake", "--threshold", "0", "--output", report);

        Assert.Equal(0, exitCode);

        JsonElement pairs = ReadReport(report).GetProperty("pairs");
        Assert.Equal(3, pairs.GetArrayLength());

        (string Left, string Right, decimal Score)[] actual = pairs.EnumerateArray()
            .Select(pair => (
                pair.GetProperty("left").GetString()!,
                pair.GetProperty("right").GetString()!,
                pair.GetProperty("score").GetDecimal()))
            .ToArray();

        var expected = new[]
        {
            ("x-copy.json", "x.json", 100m),
            ("x-copy.json", "y.json", 0m),
            ("x.json", "y.json", 0m),
        };

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Run_SchemaText_IsEmbeddedByDefaultAndOmittedWithNoEmbedFlag()
    {
        using var folders = new TempFolders();
        string input = folders.Create("embed");
        string output = folders.Create("embed-out");
        WriteFile(input, "a.json", SchemaTextA);
        WriteFile(input, "b.json", SchemaTextA);
        string withEmbed = Path.Combine(output, "with.json");
        string withoutEmbed = Path.Combine(output, "without.json");

        (int firstExit, _, _) = RunCli("--input", input, "--algorithm", "fake", "--output", withEmbed);
        (int secondExit, _, _) = RunCli("--input", input, "--algorithm", "fake", "--no-embed-schemas", "--output", withoutEmbed);

        Assert.Equal(0, firstExit);
        Assert.Equal(0, secondExit);

        JsonElement schemaText = ReadReport(withEmbed).GetProperty("schemaText");
        Assert.Equal(SchemaTextA, schemaText.GetProperty("a.json").GetString());
        Assert.Equal(SchemaTextA, schemaText.GetProperty("b.json").GetString());

        JsonElement withoutRoot = ReadReport(withoutEmbed);
        Assert.False(withoutRoot.TryGetProperty("schemaText", out _));
    }

    [Fact]
    public void Run_UnknownAlgorithm_ReturnsExitCode2AndWritesNoReport()
    {
        using var folders = new TempFolders();
        string input = folders.Create("unknown-algorithm");
        string output = folders.Create("unknown-algorithm-out");
        WriteFile(input, "a.json", SchemaTextA);
        string report = Path.Combine(output, "pairs.json");

        (int exitCode, string stdout, string stderr) = RunCli("--input", input, "--algorithm", "nope", "--output", report);

        Assert.Equal(2, exitCode);
        Assert.False(File.Exists(report));
        Assert.Contains("unknown algorithm 'nope'", stderr, StringComparison.Ordinal);
    }

    public static IEnumerable<object[]> BadArgumentCases()
    {
        yield return new object[] { Array.Empty<string>() };
        yield return new object[] { new[] { "--input" } };
        yield return new object[] { new[] { "--input", "some-folder" } };
        yield return new object[] { new[] { "--algorithm", "fake" } };
        yield return new object[] { new[] { "--input", "some-folder", "--algorithm", "fake", "--threshold", "101" } };
        yield return new object[] { new[] { "--input", "some-folder", "--algorithm", "fake", "--threshold", "-1" } };
        yield return new object[] { new[] { "--input", "some-folder", "--algorithm", "fake", "--threshold", "abc" } };
        yield return new object[] { new[] { "--input", "some-folder", "--algorithm", "fake", "--bogus" } };
        yield return new object[] { new[] { "--input", "some-folder", "--algorithm", "fake", "--granularity" } };
        yield return new object[]
        {
            new[] { "--input", "missing-folder-" + Guid.NewGuid().ToString("N"), "--algorithm", "fake" },
        };
    }

    [Theory]
    [MemberData(nameof(BadArgumentCases))]
    public void Run_BadArguments_ReturnExitCode2(string[] args)
    {
        (int exitCode, _, _) = RunCli(args);

        Assert.Equal(2, exitCode);
    }

    [Fact]
    public void Run_GranularityNode_ReturnsExitCode2WithNotAvailableYet()
    {
        (int exitCode, _, string stderr) = RunCli("--input", "whatever", "--algorithm", "fake", "--granularity", "node");

        Assert.Equal(2, exitCode);
        Assert.Equal("not available yet", stderr.Trim());
    }

    [Fact]
    public void Run_CanonicalizeOn_ReturnsExitCode2WithNotAvailableYet()
    {
        (int exitCode, _, string stderr) = RunCli("--input", "whatever", "--algorithm", "fake", "--canonicalize", "on");

        Assert.Equal(2, exitCode);
        Assert.Equal("not available yet", stderr.Trim());
    }

    [Fact]
    public void Run_AllPairsSelector_YieldsEveryIndexPair()
    {
        var selector = new AllPairsCandidateSelector();

        CandidatePair[] candidates = selector.SelectCandidates(4).ToArray();

        var expected = new[]
        {
            new CandidatePair(0, 1),
            new CandidatePair(0, 2),
            new CandidatePair(0, 3),
            new CandidatePair(1, 2),
            new CandidatePair(1, 3),
            new CandidatePair(2, 3),
        };
        Assert.Equal(expected, candidates);
        Assert.Empty(selector.SelectCandidates(0));
        Assert.Empty(selector.SelectCandidates(1));
    }

    private static (int ExitCode, string StdOut, string StdErr) RunCli(params string[] args)
    {
        TextWriter originalOut = Console.Out;
        TextWriter originalError = Console.Error;
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        Console.SetOut(stdout);
        Console.SetError(stderr);
        try
        {
            int exitCode = Program.Run(args);
            return (exitCode, stdout.ToString(), stderr.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    private static JsonElement ReadReport(string path)
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.Clone();
    }

    private static void WriteFile(string inputFolder, string relativePath, string content)
    {
        string path = Path.Combine(inputFolder, relativePath);
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private sealed class TempFolders : IDisposable
    {
        private readonly List<string> _paths = [];

        public string Create(string name)
        {
            string path = Path.Combine(Path.GetTempPath(), "jss-cli-tests", $"{name}-{Guid.NewGuid():N}");
            Directory.CreateDirectory(path);
            _paths.Add(path);
            return path;
        }

        public void Dispose()
        {
            foreach (string path in _paths)
            {
                try
                {
                    Directory.Delete(path, recursive: true);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
