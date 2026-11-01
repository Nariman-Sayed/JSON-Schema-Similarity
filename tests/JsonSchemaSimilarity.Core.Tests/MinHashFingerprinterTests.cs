using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;
using Xunit;

namespace JsonSchemaSimilarity.Core.Tests;

public class MinHashFingerprinterTests
{
    [Fact]
    public void Fingerprint_ValidSchema_ReturnsSuccessWithMinHashRepresentation()
    {
        var fingerprinter = new MinHashFingerprinter(numPermutations: 64);
        var document = new JsonSchemaDocument("{\"type\": \"object\", \"properties\": {\"id\": {\"type\": \"integer\"}}}");

        var result = fingerprinter.Fingerprint(document);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Fingerprint);
        Assert.NotEmpty(result.Fingerprint.Representation);
        
        var minHashFp = Assert.IsType<MinHashFingerprint>(result.Fingerprint);
        Assert.Equal(64, minHashFp.HashValues.Length);
    }

    [Fact]
    public void Fingerprint_InvalidJson_ReturnsSchemaInputError()
    {
        var fingerprinter = new MinHashFingerprinter();
        var document = new JsonSchemaDocument("invalid json string");

        var result = fingerprinter.Fingerprint(document);

        Assert.False(result.IsSuccess);
        Assert.IsType<SchemaInputError>(result.Error);
    }
}
