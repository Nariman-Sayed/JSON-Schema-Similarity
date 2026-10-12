using System.Globalization;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Fakes;

/// <summary>
/// A deterministic test double for <see cref="IFingerprinter"/>.
/// </summary>
/// <remarks>
/// This is NOT a research algorithm and its output has no scientific meaning. It
/// exists only so the application workflow can be built and tested before the
/// real fingerprinting approach is selected (see docs/contracts.md, section 4).
///
/// Behaviour:
/// - Empty or whitespace-only input produces a failure with
///   <see cref="SchemaInputError.EmptyInput"/>.
/// - Otherwise a deterministic token is derived from the raw text using a simple
///   non-cryptographic checksum. The same text always yields the same token;
///   different text usually yields a different token, but collisions are possible
///   and are acceptable for a test double.
/// - The text is not parsed. Malformed JSON is treated as opaque input, because
///   rejecting invalid JSON syntax is the responsibility of the input boundary,
///   not of this operation.
///
/// Checksum details: the checksum is FNV-1a-style, not standard byte-based
/// FNV-1a. It iterates the UTF-16 code units (<see cref="char"/>) of the text,
/// not its UTF-8 or UTF-16 bytes, and accumulates them in a 32-bit unsigned
/// integer with wrapping (unchecked) arithmetic.
/// </remarks>
public sealed class FakeFingerprinter : IFingerprinter
{
    private const uint FnvOffsetBasis = 2166136261;
    private const uint FnvPrime = 16777619;

    /// <inheritdoc />
    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        if (string.IsNullOrWhiteSpace(schema.RawJson))
        {
            return FingerprintResult.Failure(SchemaInputError.EmptyInput);
        }

        return FingerprintResult.Success(new FakeFingerprintValue(ComputeToken(schema.RawJson)));
    }

    private static string ComputeToken(string rawJson)
    {
        uint hash = ComputeChecksum(rawJson);

        return $"fake-fnv1a:{hash.ToString("x8", CultureInfo.InvariantCulture)}";
    }

    private static uint ComputeChecksum(string rawJson)
    {
        // Explicit wrapping arithmetic keeps the result deterministic regardless
        // of the project's checked/unchecked overflow settings.
        unchecked
        {
            uint hash = FnvOffsetBasis;
            foreach (char character in rawJson)
            {
                hash ^= character;
                hash *= FnvPrime;
            }

            return hash;
        }
    }
}
