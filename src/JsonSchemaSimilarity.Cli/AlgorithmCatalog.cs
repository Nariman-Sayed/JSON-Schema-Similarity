using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Cli;

public sealed record AlgorithmEntry(string Name, IFingerprinter Fingerprinter, ISimilarityComparer Comparer);

// The CLI keeps its own small algorithm catalog because it references Core
// only and cannot reach the AlgorithmRegistry in the Api project. The names
// and the fingerprinter/comparer pairing here duplicate that registry, so the
// two should be unified later (see docs/pipeline.md).
public sealed class AlgorithmCatalog
{
    public static AlgorithmCatalog Default { get; } = new();

    private readonly Dictionary<string, AlgorithmEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public AlgorithmCatalog()
    {
        Add(new AlgorithmEntry("fake", new FakeFingerprinter(), new FakeSimilarityComparer()));
        Add(new AlgorithmEntry("minhash", new MinHashFingerprinter(), new MinHashSimilarityComparer()));
        Add(new AlgorithmEntry("compact", new CompactFingerprinter(), new CompactSimilarityComparer()));
    }

    public bool TryResolve(string? name, out AlgorithmEntry entry)
    {
        if (!string.IsNullOrWhiteSpace(name) && _entries.TryGetValue(name, out AlgorithmEntry? found))
        {
            entry = found;
            return true;
        }

        entry = null!;
        return false;
    }

    private void Add(AlgorithmEntry entry) => _entries[entry.Name] = entry;
}
