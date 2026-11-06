namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>The outcome of attempting to add an entry to the fingerprint store.</summary>
public enum FingerprintStoreAddResult
{
    /// <summary>The entry was stored.</summary>
    Added,

    /// <summary>The entry limit or total-size limit would be exceeded.</summary>
    Full,

    /// <summary>The entry alone exceeds the per-entry size limit.</summary>
    EntryTooLarge
}
