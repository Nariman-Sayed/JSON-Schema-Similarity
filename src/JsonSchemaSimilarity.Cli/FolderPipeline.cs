using System.Diagnostics;
using System.Globalization;
using JsonSchemaSimilarity.Blaze;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Cli;

// Runs the folder pipeline: enumerate files, optionally canonicalize, split
// into units (one per file for "whole", one per node for "node"), fingerprint
// each unit exactly once, compare all candidate pairs, and write one JSON
// report. A file that cannot be read, cannot be canonicalized, or fails
// fingerprinting becomes a failure entry and the run continues.
public sealed class FolderPipeline
{
    private readonly ICandidateSelector _candidateSelector;
    private readonly Func<CliOptions, IBlazeCanonicalizer>? _canonicalizerFactory;

    public FolderPipeline()
        : this(new AllPairsCandidateSelector())
    {
    }

    public FolderPipeline(ICandidateSelector candidateSelector)
        : this(candidateSelector, null)
    {
    }

    // The factory exists so tests can run node and canonicalize modes without
    // the real Blaze binary. Program uses the default factory.
    public FolderPipeline(
        ICandidateSelector candidateSelector,
        Func<CliOptions, IBlazeCanonicalizer>? canonicalizerFactory)
    {
        ArgumentNullException.ThrowIfNull(candidateSelector);
        _candidateSelector = candidateSelector;
        _canonicalizerFactory = canonicalizerFactory;
    }

    private sealed record Unit(int Owner, string Id, string FingerprintText, string EmbedText);

    public void Run(CliOptions options, AlgorithmEntry algorithm)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(algorithm);

        Stopwatch stopwatch = Stopwatch.StartNew();

        // 1. Enumerate files and assign ids. The id is the path relative to
        //    the input folder with forward slashes, sorted with ordinal
        //    comparison so the report is stable across platforms.
        List<(string Id, string FullPath)> entries = EnumerateFiles(options.InputFolder);

        int fileCount = entries.Count;
        var workingTexts = new string?[fileCount];
        var rawTexts = new string?[fileCount];
        var fileFailureReasons = new string?[fileCount];

        IBlazeCanonicalizer? canonicalizer = options.Canonicalize
            ? (_canonicalizerFactory ?? CreateCanonicalizer)(options)
            : null;

        // 2. Read every file, and canonicalize it when requested, in parallel.
        //    Writes go to distinct array slots, so the loop body needs no lock.
        Parallel.For(
            0,
            fileCount,
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            index =>
            {
                (string id, string fullPath) = entries[index];
                string text;
                try
                {
                    text = File.ReadAllText(fullPath);
                }
                catch (Exception)
                {
                    fileFailureReasons[index] = "could not read file";
                    return;
                }

                rawTexts[index] = text;
                if (canonicalizer is null)
                {
                    workingTexts[index] = text;
                    return;
                }

                try
                {
                    workingTexts[index] = canonicalizer.Canonicalize(text).CanonicalJson;
                }
                catch (BlazeException exception)
                {
                    fileFailureReasons[index] = $"canonicalization failed: {exception.GetType().Name}";
                }
            });

        // 3. Build the units that will be fingerprinted. In "whole" mode there
        //    is one unit per readable file. In "node" mode the canonical text
        //    is split with the format 1.0 serializer and every node becomes a
        //    unit; skipped files are the ones that failed above.
        var units = new List<Unit>(fileCount);
        for (int index = 0; index < fileCount; index++)
        {
            if (fileFailureReasons[index] is not null)
            {
                continue;
            }

            string id = entries[index].Id;
            string text = workingTexts[index]!;
            if (string.Equals(options.Granularity, "node", StringComparison.Ordinal))
            {
                SerializedSchema serialized;
                try
                {
                    serialized = CanonicalNodeSerializer.Serialize(text, id);
                }
                catch (Exception exception) when (exception is FormatException or System.Text.Json.JsonException)
                {
                    fileFailureReasons[index] = $"serialization failed: {exception.GetType().Name}";
                    continue;
                }

                foreach ((string nodeId, string nodeText) in serialized.Nodes)
                {
                    units.Add(new Unit(index, $"{id}#{nodeId}", nodeText, nodeText));
                }
            }
            else
            {
                units.Add(new Unit(index, id, text, rawTexts[index]!));
            }
        }

        // 4. Fingerprint every unit exactly once, in parallel.
        var unitFingerprints = new Fingerprint?[units.Count];
        var unitFailureReasons = new string?[units.Count];
        Parallel.For(
            0,
            units.Count,
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            index =>
            {
                FingerprintResult result = algorithm.Fingerprinter.Fingerprint(
                    new JsonSchemaDocument(units[index].FingerprintText));
                if (result.IsSuccess && result.Fingerprint is not null)
                {
                    unitFingerprints[index] = result.Fingerprint;
                }
                else
                {
                    unitFailureReasons[index] = $"fingerprinting failed: {result.Error}";
                }
            });

        var failures = new List<FailureEntry>();
        for (int index = 0; index < fileCount; index++)
        {
            if (fileFailureReasons[index] is not null)
            {
                failures.Add(new FailureEntry(entries[index].Id, fileFailureReasons[index]!));
            }
        }

        var owners = new List<int>(units.Count);
        var fingerprintedIds = new List<string>(units.Count);
        var fingerprintValues = new List<Fingerprint>(units.Count);
        var schemas = new List<SchemaSummary>(units.Count);
        var embedTextById = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int index = 0; index < units.Count; index++)
        {
            if (unitFailureReasons[index] is not null)
            {
                failures.Add(new FailureEntry(units[index].Id, unitFailureReasons[index]!));
                continue;
            }

            owners.Add(units[index].Owner);
            fingerprintedIds.Add(units[index].Id);
            fingerprintValues.Add(unitFingerprints[index]!);
            schemas.Add(new SchemaSummary(units[index].Id, unitFingerprints[index]!.Representation.Length));
            embedTextById[units[index].Id] = units[index].EmbedText;
        }

        // 5. Compare pairs through the candidate selector. AllPairs compares
        //    every pair i<j, so the number of comparisons is N(N-1)/2. In node
        //    mode nodes from the same file are not compared with each other.
        var pairs = new List<PairEntry>();
        int comparedPairs = 0;
        int incomparablePairs = 0;
        foreach (CandidatePair candidate in _candidateSelector.SelectCandidates(fingerprintValues.Count))
        {
            if (string.Equals(options.Granularity, "node", StringComparison.Ordinal) &&
                owners[candidate.LeftIndex] == owners[candidate.RightIndex])
            {
                continue;
            }

            comparedPairs++;

            SimilarityResult result = algorithm.Comparer.Compare(
                fingerprintValues[candidate.LeftIndex],
                fingerprintValues[candidate.RightIndex]);
            if (!result.IsSuccess || result.Score is null)
            {
                incomparablePairs++;
                continue;
            }

            decimal score = decimal.Round(result.Score.Value, 2, MidpointRounding.AwayFromZero);
            if (score >= options.Threshold)
            {
                pairs.Add(new PairEntry(
                    fingerprintedIds[candidate.LeftIndex],
                    fingerprintedIds[candidate.RightIndex],
                    score));
            }
        }

        pairs.Sort(static (left, right) =>
        {
            int byScore = right.Score.CompareTo(left.Score);
            if (byScore != 0)
            {
                return byScore;
            }

            int byLeft = string.CompareOrdinal(left.Left, right.Left);
            if (byLeft != 0)
            {
                return byLeft;
            }

            return string.CompareOrdinal(left.Right, right.Right);
        });

        // 6. Embed the text of the ids that appear in pairs, unless the run was
        //    started with --no-embed-schemas. Whole mode embeds the raw file
        //    text; node mode embeds the node string.
        IReadOnlyDictionary<string, string>? schemaText = null;
        if (!options.NoEmbedSchemas)
        {
            var idsInPairs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (PairEntry pair in pairs)
            {
                idsInPairs.Add(pair.Left);
                idsInPairs.Add(pair.Right);
            }

            var embedded = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in idsInPairs)
            {
                embedded[id] = embedTextById[id];
            }

            schemaText = embedded;
        }

        var report = new PipelineReport(
            FormatVersion: 1,
            Run: new RunSummary(
                Algorithm: algorithm.Name,
                Granularity: options.Granularity,
                Canonicalize: options.Canonicalize,
                Threshold: options.Threshold,
                InputFolder: GetInputFolderName(options.InputFolder),
                FileCount: fileCount,
                FingerprintedCount: fingerprintValues.Count,
                FailedCount: failures.Count,
                ComparedPairs: comparedPairs,
                IncomparablePairs: incomparablePairs,
                RepoCommit: options.RepoCommit,
                BlazeCommit: options.BlazeCommit),
            Failures: failures,
            Schemas: schemas,
            Pairs: pairs,
            SchemaText: schemaText);

        ReportJsonWriter.WriteToFile(report, options.OutputPath);

        // Informal timing line, stderr only. Timings never go into the report.
        stopwatch.Stop();
        Console.Error.WriteLine(string.Format(
            CultureInfo.InvariantCulture,
            "processed {0} files, fingerprinted {1}, failed {2}; compared {3} pairs, kept {4}, in {5} ms",
            fileCount,
            fingerprintValues.Count,
            failures.Count,
            comparedPairs,
            pairs.Count,
            stopwatch.Elapsed.TotalMilliseconds.ToString("0", CultureInfo.InvariantCulture)));
    }

    private static IBlazeCanonicalizer CreateCanonicalizer(CliOptions options) =>
        new BlazeCanonicalizer(new ProcessRunner(), new BlazeCanonicalizerOptions
        {
            ExecutablePath = options.BlazePath!,
            BlazeCommit = options.BlazeCommit,
        });

    private static List<(string Id, string FullPath)> EnumerateFiles(string inputFolder)
    {
        var entries = new List<(string Id, string FullPath)>();
        foreach (string fullPath in Directory.EnumerateFiles(inputFolder, "*.json", SearchOption.AllDirectories))
        {
            string id = Path.GetRelativePath(inputFolder, fullPath).Replace('\\', '/');
            entries.Add((id, fullPath));
        }

        entries.Sort(static (left, right) => string.CompareOrdinal(left.Id, right.Id));
        return entries;
    }

    private static string GetInputFolderName(string inputFolder)
    {
        string trimmed = inputFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? trimmed : name;
    }
}
