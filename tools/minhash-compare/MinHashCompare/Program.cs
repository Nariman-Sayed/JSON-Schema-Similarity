using System.Globalization;
using System.Text.Json;
using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;

// Prints C# MinHash-128 similarity scores for labelled schema pairs, in the
// same format as tools/minhash-compare/compare_minhash.py.
//
// Run from the repository root:
//     dotnet run --project tools/minhash-compare/MinHashCompare

const string PairIds = "CASE-01,CASE-02,CASE-04,CASE-05,CASE-08,CASE-09,CASE-10,CASE-11";

var repoRoot = FindRepoRoot(AppContext.BaseDirectory);
var pairsPath = Path.Combine(repoRoot, "docs", "research", "dataset", "labelled-pairs.json");
var schemaDir = Path.Combine(repoRoot, "docs", "research", "dataset", "schemas");

using var pairsDoc = JsonDocument.Parse(File.ReadAllText(pairsPath));
var pairs = pairsDoc.RootElement.GetProperty("pairs").EnumerateArray()
    .ToDictionary(p => p.GetProperty("id").GetString()!);

var comparer = new MinHashSimilarityComparer();

Console.WriteLine($"{"Pair",-8} | {"Expected",-14} | {"C# MinHash-128"}");
Console.WriteLine(new string('-', 42));
foreach (var pairId in PairIds.Split(','))
{
    var pair = pairs[pairId];
    var left = Fingerprint(schemaDir, pair.GetProperty("schema_a").GetString()!);
    var right = Fingerprint(schemaDir, pair.GetProperty("schema_b").GetString()!);
    var result = comparer.Compare(left, right);
    // SimilarityResult carries a percentage in [0, 100]; print it as a
    // fraction in [0, 1] with round-half-even to match Python's formatting.
    var score = result.Score is { } percentage
        ? Math.Round(percentage / 100m, 2, MidpointRounding.ToEven)
        : 0m;
    Console.WriteLine(
        $"{pairId,-8} | {pair.GetProperty("expected_relationship").GetString()!,-14} | {score.ToString("0.00", CultureInfo.InvariantCulture)}");
}

static Fingerprint Fingerprint(string schemaDir, string fileName)
{
    var json = File.ReadAllText(Path.Combine(schemaDir, fileName));
    var result = new MinHashFingerprinter().Fingerprint(new JsonSchemaDocument(json));
    if (!result.IsSuccess)
    {
        throw new InvalidOperationException($"Fingerprinting failed for {fileName}: {result.Error}");
    }

    return result.Fingerprint!;
}

static string FindRepoRoot(string start)
{
    var dir = new DirectoryInfo(start);
    while (dir is not null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "docs", "research", "dataset", "labelled-pairs.json")))
        {
            return dir.FullName;
        }

        dir = dir.Parent;
    }

    throw new InvalidOperationException(
        "Could not find docs/research/dataset/labelled-pairs.json above " + start);
}
