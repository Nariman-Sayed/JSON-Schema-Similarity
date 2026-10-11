using JsonSchemaSimilarity.Core.Contracts;
using JsonSchemaSimilarity.Core.Fakes;

namespace JsonSchemaSimilarity.Core.Tests;

public class FakeSimilarityTests
{
    private const string SchemaA = """{"type":"object"}""";
    private const string SchemaB = """{"type":"array"}""";

    [Fact]
    public void Compare_IdenticalText_ReturnsSame()
    {
        ISimilarity similarity = new FakeSimilarity();

        SimilarityResult result = similarity.Compare(
            new JsonSchemaDocument(SchemaA),
            new JsonSchemaDocument(SchemaA));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(SimilarityClassification.Same, result.Classification);
    }

    [Fact]
    public void Compare_DifferentText_ReturnsDifferent()
    {
        ISimilarity similarity = new FakeSimilarity();

        SimilarityResult result = similarity.Compare(
            new JsonSchemaDocument(SchemaA),
            new JsonSchemaDocument(SchemaB));

        Assert.True(result.IsSuccess);
        Assert.Equal(SimilarityClassification.Different, result.Classification);
    }

    [Fact]
    public void Compare_WhitespaceDifference_ReturnsDifferent()
    {
        // Documents the fake's exact-text rule; this is NOT a semantic comparison.
        ISimilarity similarity = new FakeSimilarity();

        SimilarityResult result = similarity.Compare(
            new JsonSchemaDocument("""{"a":1}"""),
            new JsonSchemaDocument("""{ "a": 1 }"""));

        Assert.Equal(SimilarityClassification.Different, result.Classification);
    }

    [Theory]
    [InlineData("", """{"type":"object"}""")]
    [InlineData("""{"type":"object"}""", "  ")]
    public void Compare_BlankInput_ReturnsInvalidSchemaFailure(string left, string right)
    {
        ISimilarity similarity = new FakeSimilarity();

        SimilarityResult result = similarity.Compare(
            new JsonSchemaDocument(left),
            new JsonSchemaDocument(right));

        Assert.False(result.IsSuccess);
        Assert.Null(result.Classification);
        Assert.Equal(SchemaInputError.InvalidSchema, result.Error);
    }

    [Fact]
    public void Compare_NullArguments_Throw()
    {
        ISimilarity similarity = new FakeSimilarity();
        var document = new JsonSchemaDocument(SchemaA);

        Assert.Throws<ArgumentNullException>(() => similarity.Compare(null!, document));
        Assert.Throws<ArgumentNullException>(() => similarity.Compare(document, null!));
    }
}
