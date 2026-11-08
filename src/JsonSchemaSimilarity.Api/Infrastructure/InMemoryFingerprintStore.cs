using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>
/// A bounded, process-local fingerprint store backed by a dictionary.
/// </summary>
/// <remarks>
/// One lock protects the dictionary and both counters so that capacity checks
/// and insertion are atomic. Reads also take the lock and return complete
/// immutable entries. Entries are never evicted; once a limit is reached, new
/// adds are rejected until an entry is deleted.
/// </remarks>
public sealed class InMemoryFingerprintStore : IFingerprintStore
{
    private readonly object _lock = new();
    private readonly Dictionary<Guid, FingerprintEntry> _entries = new();
    private readonly FingerprintStoreOptions _options;
    private long _totalBytes;

    /// <summary>Creates a store with the supplied limits.</summary>
    public InMemoryFingerprintStore(FingerprintStoreOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <inheritdoc />
    public FingerprintStoreAddResult TryAdd(
        Fingerprint fingerprint,
        string algorithm,
        long sizeBytes,
        out FingerprintEntry? entry)
    {
        ArgumentNullException.ThrowIfNull(fingerprint);
        ArgumentException.ThrowIfNullOrWhiteSpace(algorithm);
        ArgumentOutOfRangeException.ThrowIfNegative(sizeBytes);

        if (sizeBytes > _options.MaxEntryBytes)
        {
            entry = null;
            return FingerprintStoreAddResult.EntryTooLarge;
        }

        lock (_lock)
        {
            if (_entries.Count >= _options.MaxEntries ||
                sizeBytes > _options.MaxTotalBytes - _totalBytes)
            {
                entry = null;
                return FingerprintStoreAddResult.Full;
            }

            entry = new FingerprintEntry(
                Guid.NewGuid(),
                fingerprint,
                algorithm,
                DateTimeOffset.UtcNow,
                sizeBytes);

            _entries.Add(entry.Id, entry);
            _totalBytes += sizeBytes;
            return FingerprintStoreAddResult.Added;
        }
    }

    /// <inheritdoc />
    public bool TryGet(Guid id, out FingerprintEntry? entry)
    {
        lock (_lock)
        {
            return _entries.TryGetValue(id, out entry);
        }
    }

    /// <inheritdoc />
    public bool Remove(Guid id)
    {
        lock (_lock)
        {
            if (!_entries.Remove(id, out FingerprintEntry? entry))
            {
                return false;
            }

            _totalBytes -= entry.SizeBytes;
            return true;
        }
    }
}
