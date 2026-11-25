using JsonSchemaSimilarity.Blaze;
using JsonSchemaSimilarity.Blaze.Tests.Fakes;
using JsonSchemaSimilarity.Core.Contracts;
using Xunit;

namespace JsonSchemaSimilarity.Blaze.Tests;

public class CanonicalizingFingerprinterTests
{
    [Fact]
    public void Fingerprint_PassesCanonicalTextNotOriginalTextToInnerFingerprinter()
    {
        var canonicalizer = new StubCanonicalizer
        {
            Result = new BlazeCanonicalizationResult("{ \"canonical\": true }", "http://json-schema.org/draft-03/schema#", null),
        };
        var inner = new CapturingFingerprinter();
        var fingerprinter = new CanonicalizingFingerprinter(canonicalizer, inner);

        fingerprinter.Fingerprint(new JsonSchemaDocument("{ \"raw\": true }"));

        var received = Assert.Single(inner.Received);
        Assert.Equal("{ \"canonical\": true }", received.RawJson);
    }

    [Fact]
    public void Fingerprint_ReturnsTheInnerResult()
    {
        var canonicalizer = new StubCanonicalizer
        {
            Result = new BlazeCanonicalizationResult("{}", "http://json-schema.org/draft-03/schema#", null),
        };
        var expected = FingerprintResult.Success(new StubFingerprint("inner-fingerprint"));
        var inner = new CapturingFingerprinter { Result = expected };
        var fingerprinter = new CanonicalizingFingerprinter(canonicalizer, inner);

        FingerprintResult actual = fingerprinter.Fingerprint(new JsonSchemaDocument("{}"));

        Assert.Same(expected, actual);
    }

    [Fact]
    public void Fingerprint_NullDocument_ThrowsArgumentNullException()
    {
        var fingerprinter = new CanonicalizingFingerprinter(new StubCanonicalizer(), new CapturingFingerprinter());

        Assert.Throws<ArgumentNullException>(() => fingerprinter.Fingerprint(null!));
    }

    [Fact]
    public void Fingerprint_CanonicalizerThrowsUnsupportedDraft_ExceptionPropagatesAndInnerIsNotCalled()
    {
        var canonicalizer = new StubCanonicalizer
        {
            ExceptionToThrow = new UnsupportedDraftException(
                "http://json-schema.org/draft-07/schema#",
                BlazeCanonicalizerOptions.DefaultSupportedDrafts),
        };
        var inner = new CapturingFingerprinter();
        var fingerprinter = new CanonicalizingFingerprinter(canonicalizer, inner);

        Assert.Throws<UnsupportedDraftException>(
            () => fingerprinter.Fingerprint(new JsonSchemaDocument("{ \"$schema\": \"http://json-schema.org/draft-07/schema#\" }")));

        Assert.Empty(inner.Received);
    }

    [Fact]
    public void Fingerprint_CanonicalizerThrowsBlazeFailed_ExceptionPropagates()
    {
        var canonicalizer = new StubCanonicalizer
        {
            ExceptionToThrow = new BlazeFailedException(1, "boom"),
        };
        var inner = new CapturingFingerprinter();
        var fingerprinter = new CanonicalizingFingerprinter(canonicalizer, inner);

        Assert.Throws<BlazeFailedException>(() => fingerprinter.Fingerprint(new JsonSchemaDocument("{}")));

        Assert.Empty(inner.Received);
    }
}
