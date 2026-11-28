using System.Diagnostics;
using System.Globalization;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Cli;

// Runs the folder pipeline: enumerate files, fingerprint each file exactly
// once, compare all candidate pairs, and write one JSON report. A file that
// cannot be read, is empty, or fails fingerprinting becomes a failure entry
// and the run continues.
public sealed class FolderPipeline
{
    private readonly ICandidateSelector _candidateSelector;

    public FolderPipeline()
        : this(new AllPairsCandidateSelector())
    {
    }

    public FolderPipeline(ICandidateSelector candidateSelector)
    {
        ArgumentNullException.ThrowIfNull(candidateSelector);
        _candidateSelector = candidateSelector;
    }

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
        var fingerprints = new Fingerprint?[fileCount];
        var rawTexts = new string?[fileCount];
        var failureReasons = new string?[fileCount];

        // 2. Fingerprint every file exactly once, in parallel with bounded
        //    parallelism. Writes go to distinct array slots, so the loop body
        //    needs no locking.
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
                    failureReasons[index] = "could not read file";
                    return;
                }

                FingerprintResult result = algorithm.Fingerprinter.Fingerprint(new JsonSchemaDocument(text));
                if (result.IsSuccess && result.Fingerprint is not null)
                {
                    fingerprints[index] = result.Fingerprint;
                    if (!options.NoEmbedSchemas)
                    {
                        rawTexts[index] = text;
                    }
                }
                else
                {
                    // The current MinHash fingerprinter maps bad JSON to the
                    // EmptyInput error, so such files land here with that
                    // reason. See docs/pipeline.md.
                    failureReasons[index] = $"fingerprinting failed: {result.Error}";
                }
            });

        var failures = new List<FailureEntry>(fileCount);
        var fingerprintedIds = new List<string>(fileCount);
        var fingerprintValues = new List<Fingerprint>(fileCount);
        var schemas = new List<SchemaSummary>(fileCount);
        for (int index = 0; index < fileCount; index++)
        {
            if (failureReasons[index] is not null)
            {
                failures.Add(new FailureEntry(entries[index].Id, failureReasons[index]!));
                continue;
            }

            fingerprintedIds.Add(entries[index].Id);
            fingerprintValues.Add(fingerprints[index]!);
            schemas.Add(new SchemaSummary(entries[index].Id, fingerprints[index]!.Representation.Length));
        }

        // 3. Compare pairs through the candidate selector. AllPairs compares
        //    every pair i<j, so the number of comparisons is N(N-1)/2. A
        //    candidate generation step can replace the selector later without
        //    changing this loop.
        var pairs = new List<PairEntry>();
        int comparedPairs = 0;
        int incomparablePairs = 0;
        foreach (CandidatePair candidate in _candidateSelector.SelectCandidates(fingerprintValues.Count))
        {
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

        // 4. Embed the raw text of the ids that appear in pairs, unless the
        //    run was started with --no-embed-schemas.
        IReadOnlyDictionary<string, string>? schemaText = null;
        if (!options.NoEmbedSchemas)
        {
            var idsInPairs = new SortedSet<string>(StringComparer.Ordinal);
            foreach (PairEntry pair in pairs)
            {
                idsInPairs.Add(pair.Left);
                idsInPairs.Add(pair.Right);
            }

            var textById = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int index = 0; index < fileCount; index++)
            {
                if (rawTexts[index] is not null)
                {
                    textById[entries[index].Id] = rawTexts[index]!;
                }
            }

            var embedded = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string id in idsInPairs)
            {
                embedded[id] = textById[id];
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
