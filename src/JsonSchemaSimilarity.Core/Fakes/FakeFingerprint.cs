using System.Globalization;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Fakes;

/// <summary>
/// A deterministic test double for <see cref="IFingerprint"/>.
/// </summary>
/// <remarks>
/// This is NOT a research algorithm and its output has no scientific meaning. It
/// exists only so the application workflow and the API boundary can be built and
/// tested before the real fingerprinting approach is selected (see
/// docs/contracts.md, section 4).
///
/// Behaviour:
/// - Blank or whitespace-only input produces a failure with
///   <see cref="SchemaInputError.InvalidSchema"/>.
/// - Otherwise a deterministic token is derived from the raw text using a simple
///   non-cryptographic checksum. The same text always yields the same token;
///   different text usually yields a different token, but collisions are possible
///   and are acceptable for a test double.
/// </remarks>
public sealed class FakeFingerprint : IFingerprint
{
    private const uint FnvOffsetBasis = 2166136261;
    private const uint FnvPrime = 16777619;

    /// <inheritdoc />
    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        if (string.IsNullOrWhiteSpace(schema.RawJson))
        {
            return FingerprintResult.Failure(SchemaInputError.InvalidSchema);
        }

        return FingerprintResult.Success(new FakeFingerprintValue(ComputeToken(schema.RawJson)));
    }

    private static string ComputeToken(string rawJson)
    {
        // Deterministic placeholder. This is a simple FNV-1a style checksum over
        // the raw text, not a real fingerprinting algorithm.
        uint hash = FnvOffsetBasis;
        foreach (char character in rawJson)
        {
            hash ^= character;
            hash *= FnvPrime;
        }

        return $"fake-fnv1a:{hash.ToString("x8", CultureInfo.InvariantCulture)}";
    }
}
