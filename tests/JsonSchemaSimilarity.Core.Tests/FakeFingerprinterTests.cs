using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests;

public class FakeFingerprinterTests
{
    private const string SampleSchema = """{"type":"object","properties":{"id":{"type":"string"}}}""";

    [Fact]
    public void Fingerprint_SameInput_ProducesEqualFingerprints()
    {
        IFingerprinter fingerprinter = new FakeFingerprinter();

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
        IFingerprinter fingerprinter = new FakeFingerprinter();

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
        IFingerprinter fingerprinter = new FakeFingerprinter();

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
    public void Fingerprint_BlankInput_ReturnsEmptyInputFailure(string rawJson)
    {
        IFingerprinter fingerprinter = new FakeFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(rawJson));

        Assert.False(result.IsSuccess);
        Assert.Null(result.Fingerprint);
        Assert.Equal(SchemaInputError.EmptyInput, result.Error);
    }

    [Fact]
    public void Fingerprint_NullDocument_Throws()
    {
        IFingerprinter fingerprinter = new FakeFingerprinter();

        Assert.Throws<ArgumentNullException>(() => fingerprinter.Fingerprint(null!));
    }

    [Fact]
    public void Fingerprint_MalformedJsonText_IsTreatedAsOpaqueInput()
    {
        // The Core does not parse JSON. Rejecting malformed JSON syntax is the
        // responsibility of the input boundary, such as an HTTP request handler.
        IFingerprinter fingerprinter = new FakeFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument("{ not valid json"));

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Fingerprint);
    }

    [Theory]
    [InlineData("""{"type":"object"}""", "fake-fnv1a:9abfc9b4")]
    [InlineData(SampleSchema, "fake-fnv1a:400648ad")]
    public void Fingerprint_KnownInput_ProducesDocumentedDeterministicToken(string rawJson, string expectedRepresentation)
    {
        // Fixed vectors computed from the documented fake checksum. They guard the
        // fake's determinism and the stable representation contract.
        IFingerprinter fingerprinter = new FakeFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(rawJson));

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedRepresentation, result.Fingerprint!.Representation);
    }

    [Fact]
    public void Fingerprint_Representation_IsStableText()
    {
        IFingerprinter fingerprinter = new FakeFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(SampleSchema));

        Assert.True(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Fingerprint!.Representation));
    }

    [Fact]
    public void JsonSchemaDocument_NullText_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new JsonSchemaDocument(null!));
    }
}
