using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Algorithms;

/// <summary>
/// The compact-bbit-minhash-v1 fingerprint: an 11-character exact-equality
/// prefix and a 66-byte 4-bit MinHash signature.
/// </summary>
/// <remarks>
/// The textual representation is always
/// <c>&lt;11-char exact prefix&gt;:&lt;88-char Base64URL signature&gt;</c>, which
/// is exactly 100 ASCII characters. The layout is defined by
/// docs/research/fingerprint-candidates/COMPACT_FINGERPRINT_SPEC.md.
/// </remarks>
public sealed record CompactFingerprint(string ExactPrefix, byte[] Signature) : Fingerprint
{
    /// <summary>The number of 4-bit MinHash slots.</summary>
    public const int SlotCount = 132;

    /// <summary>The number of bytes in the packed signature.</summary>
    public const int SignatureBytes = SlotCount / 2;

    /// <inheritdoc />
    public override string Representation => $"{ExactPrefix}:{Base64Url.Encode(Signature)}";

    /// <summary>
    /// Compares by value. The record's generated equality would compare the
    /// signature array by reference, which would make two fingerprints of the
    /// same schema unequal; this override compares the array contents instead.
    /// </summary>
    public bool Equals(CompactFingerprint? other)
    {
        return other is not null
            && string.Equals(ExactPrefix, other.ExactPrefix, StringComparison.Ordinal)
            && Signature.AsSpan().SequenceEqual(other.Signature);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(ExactPrefix, StringComparer.Ordinal);
        hash.AddBytes(Signature);
        return hash.ToHashCode();
    }
}
