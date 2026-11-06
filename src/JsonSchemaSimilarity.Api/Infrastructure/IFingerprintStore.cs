using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>
/// A process-local store of fingerprints that can be compared by identifier.
/// </summary>
/// <remarks>
/// The store is not durable: entries are lost when the process exits. It stores
/// fingerprint values, not schema text. Implementations assign the identifier and
/// creation time, and reject new entries rather than evicting existing ones.
/// </remarks>
public interface IFingerprintStore
{
    /// <summary>
    /// Tries to add an entry. A rejected add does not insert anything or consume
    /// capacity.
    /// </summary>
    /// <param name="fingerprint">The fingerprint value to store.</param>
    /// <param name="algorithm">The algorithm name to store as supplied.</param>
    /// <param name="sizeBytes">
    /// The UTF-8 byte count of the fingerprint's textual representation.
    /// </param>
    /// <param name="entry">The created entry when the result is <see cref="FingerprintStoreAddResult.Added"/>.</param>
    FingerprintStoreAddResult TryAdd(
        Fingerprint fingerprint,
        string algorithm,
        long sizeBytes,
        out FingerprintEntry? entry);

    /// <summary>Tries to retrieve an entry by identifier.</summary>
    bool TryGet(Guid id, out FingerprintEntry? entry);

    /// <summary>Removes an entry by identifier and returns whether it existed.</summary>
    bool Remove(Guid id);
}
