using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests;

public class FakeFingerprintTests
{
    private const string SampleSchema = """{"type":"object","properties":{"id":{"type":"string"}}}""";

    [Fact]
    public void Fingerprint_SameInput_ProducesEqualFingerprints()
    {
        IFingerprint fingerprinter = new FakeFingerprint();

        FingerprintResult first = fingerprinter.Fingerprint(new JsonSchemaDocument(SampleSchema));
        FingerprintResult second = fingerprinter.Fingerprint(new JsonSchemaDocument(SampleSchema));

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.NotNull(first.Fingerprint);
        Assert.NotNull(second.Fingerprint);
        Assert.Equal(first.Fingerprint, second.Fingerprint);
    }

    [Fact]
    public void Fingerprint_DifferentInput_ProducesDifferentFingerprints()
    {
        IFingerprint fingerprinter = new FakeFingerprint();

        FingerprintResult first = fingerprinter.Fingerprint(new JsonSchemaDocument("""{"type":"string"}"""));
        FingerprintResult second = fingerprinter.Fingerprint(new JsonSchemaDocument("""{"type":"number"}"""));

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.NotEqual(first.Fingerprint, second.Fingerprint);
    }

    [Fact]
    public void Fingerprint_SameTextWithDifferentWhitespace_ProducesDifferentFingerprints()
    {
        // Documents the fake's exact-text rule; this is NOT a semantic comparison.
        IFingerprint fingerprinter = new FakeFingerprint();

        FingerprintResult first = fingerprinter.Fingerprint(new JsonSchemaDocument("""{"a":1}"""));
        FingerprintResult second = fingerprinter.Fingerprint(new JsonSchemaDocument("""{ "a": 1 }"""));

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.NotEqual(first.Fingerprint, second.Fingerprint);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void Fingerprint_BlankInput_ReturnsInvalidSchemaFailure(string rawJson)
    {
        IFingerprint fingerprinter = new FakeFingerprint();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(rawJson));

        Assert.False(result.IsSuccess);
        Assert.Null(result.Fingerprint);
        Assert.Equal(SchemaInputError.InvalidSchema, result.Error);
    }

    [Fact]
    public void Fingerprint_NullDocument_Throws()
    {
        IFingerprint fingerprinter = new FakeFingerprint();

        Assert.Throws<ArgumentNullException>(() => fingerprinter.Fingerprint(null!));
    }

    [Fact]
    public void JsonSchemaDocument_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new JsonSchemaDocument(null!));
    }
}
