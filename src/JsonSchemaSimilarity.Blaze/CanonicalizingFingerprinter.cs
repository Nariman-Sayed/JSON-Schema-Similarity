using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// An <see cref="IFingerprinter"/> decorator that canonicalizes the schema text
/// with Blaze before fingerprinting.
/// </summary>
/// <remarks>
/// The decorator passes the canonical JSON text, not the original text, to the
/// inner fingerprinter.
///
/// <see cref="BlazeException"/> instances are not mapped to
/// <see cref="FingerprintResult"/>: <see cref="SchemaInputError"/> currently has
/// one value (<see cref="SchemaInputError.EmptyInput"/>), and Core is not
/// changed by the wrapper. The exceptions propagate to the caller instead. The
/// inner fingerprinter keeps its own behaviour, for example the MinHash worked
/// example in Core.
/// </remarks>
public sealed class CanonicalizingFingerprinter : IFingerprinter
{
    private readonly IBlazeCanonicalizer _canonicalizer;
    private readonly IFingerprinter _inner;

    public CanonicalizingFingerprinter(IBlazeCanonicalizer canonicalizer, IFingerprinter inner)
    {
        _canonicalizer = canonicalizer ?? throw new ArgumentNullException(nameof(canonicalizer));
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    /// <inheritdoc />
    /// <exception cref="BlazeException">
    /// Propagated from the canonicalizer. It is not mapped to a
    /// <see cref="FingerprintResult"/> failure.
    /// </exception>
    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        BlazeCanonicalizationResult canonical = _canonicalizer.Canonicalize(schema.RawJson);
        return _inner.Fingerprint(new JsonSchemaDocument(canonical.CanonicalJson));
    }
}
