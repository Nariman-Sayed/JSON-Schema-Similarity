using JsonSchemaSimilarity.Blaze;

namespace JsonSchemaSimilarity.Blaze.Tests.Fakes;

/// <summary>
/// A fake canonicalizer for decorator tests. It records the input and returns
/// the configured result or throws the configured exception.
/// </summary>
public sealed class StubCanonicalizer : IBlazeCanonicalizer
{
    public BlazeCanonicalizationResult? Result { get; set; }

    public Exception? ExceptionToThrow { get; set; }

    public string? ReceivedSchemaJson { get; private set; }

    public BlazeCanonicalizationResult Canonicalize(string schemaJson)
    {
        ReceivedSchemaJson = schemaJson;

        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        return Result ?? throw new InvalidOperationException("Set Result before using StubCanonicalizer.");
    }
}
