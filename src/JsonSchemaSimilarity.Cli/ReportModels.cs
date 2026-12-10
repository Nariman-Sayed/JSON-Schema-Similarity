using System.Text.Json.Serialization;

namespace JsonSchemaSimilarity.Cli;

// The report shape is fixed by formatVersion 1. Members are declared in the
// order in which they must appear in the JSON output. Serialization uses a
// camelCase naming policy, so the JSON member names match the documented
// report format in docs/pipeline.md.
public sealed record PipelineReport(
    int FormatVersion,
    RunSummary Run,
    IReadOnlyList<FailureEntry> Failures,
    IReadOnlyList<SchemaSummary> Schemas,
    IReadOnlyList<PairEntry> Pairs,
    // Omitted entirely with --no-embed-schemas. Null is not ignored anywhere
    // else, because run.repoCommit and run.blazeCommit must be written as
    // null when the options are absent.
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyDictionary<string, string>? SchemaText);

public sealed record RunSummary(
    string Algorithm,
    string Granularity,
    bool Canonicalize,
    int Threshold,
    string InputFolder,
    int FileCount,
    int FingerprintedCount,
    int FailedCount,
    int ComparedPairs,
    int IncomparablePairs,
    string? RepoCommit,
    string? BlazeCommit);

public sealed record FailureEntry(string Id, string Reason);

public sealed record SchemaSummary(string Id, int FingerprintLength);

public sealed record PairEntry(string Left, string Right, decimal Score);
