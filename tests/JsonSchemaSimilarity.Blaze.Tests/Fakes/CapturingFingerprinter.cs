using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Blaze.Tests.Fakes;

/// <summary>
/// A fake inner fingerprinter that records the documents it receives and
/// returns a configured result.
/// </summary>
public sealed record StubFingerprint(string Value) : Fingerprint
{
    public override string Representation => Value;
}

public sealed class CapturingFingerprinter : IFingerprinter
{
    public List<JsonSchemaDocument> Received { get; } = new();

    public FingerprintResult Result { get; set; } =
        FingerprintResult.Success(new StubFingerprint("stub"));

    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        Received.Add(schema);
        return Result;
    }
}
