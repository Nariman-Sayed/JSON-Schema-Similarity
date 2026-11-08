namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>
/// Capacity limits for the in-memory fingerprint store.
/// </summary>
/// <remarks>
/// The defaults are arbitrary placeholders, not measured values. Sizes are
/// estimated from the UTF-8 byte count of each fingerprint's textual
/// representation; they are not measurements of CLR heap usage.
/// </remarks>
public sealed class FingerprintStoreOptions
{
    /// <summary>The configuration section name used to bind these options.</summary>
    public const string SectionName = "FingerprintStore";

    /// <summary>Gets or sets the maximum number of stored entries.</summary>
    public int MaxEntries { get; set; } = 1_000;

    /// <summary>Gets or sets the maximum summed representation size of all entries.</summary>
    public long MaxTotalBytes { get; set; } = 64 * 1024 * 1024;

    /// <summary>Gets or sets the maximum representation size of one entry.</summary>
    public long MaxEntryBytes { get; set; } = 2 * 1024 * 1024;
}
