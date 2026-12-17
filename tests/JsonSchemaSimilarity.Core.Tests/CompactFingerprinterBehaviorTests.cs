using System.Text.RegularExpressions;
using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests;

/// <summary>
/// Behaviour tests for the compact algorithm that are not part of the reusable
/// contract classes: representation shape, value equality, and the rule that a
/// non-exact pair can never reach 100.
/// </summary>
public class CompactFingerprinterBehaviorTests
{
    private const string PlainSchema = """{"type":"string"}""";
    private const string MetadataOnlyChange =
        """{"type":"string","title":"A title","description":"Words"}""";
    private const string ReorderedPlainSchema = """{ "type" : "string" }""";
    private const string DifferentSchema = """{"type":"integer","minimum":18}""";

    private static readonly Regex Shape =
        new("^[A-Za-z0-9_-]{11}:[A-Za-z0-9_-]{88}$", RegexOptions.CultureInvariant);

    [Fact]
    public void Representation_AlwaysMatchesTheCompactShape()
    {
        Fingerprint fingerprint = Fingerprint(PlainSchema);

        Assert.Matches(Shape, fingerprint.Representation);
        Assert.Equal(100, fingerprint.Representation.Length);
    }

    [Fact]
    public void Fingerprint_SameSchemaTwice_IsValueEqual()
    {
        Fingerprint first = Fingerprint(PlainSchema);
        Fingerprint second = Fingerprint(PlainSchema);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Compare_WhitespaceOnlyAndKeyOrderDifferences_ReturnsMaximum()
    {
        decimal score = Compare(PlainSchema, ReorderedPlainSchema);

        Assert.Equal(SimilarityResult.MaximumScore, score);
    }

    [Fact]
    public void Compare_MetadataOnlyChange_ScoresBelowMaximum()
    {
        decimal score = Compare(PlainSchema, MetadataOnlyChange);

        // Metadata is excluded from the structural tokens but included in the
        // exact prefix, so the canonical bytes differ and the score is capped at
        // 99.9 by the non-exact rule.
        Assert.True(score < SimilarityResult.MaximumScore);
        Assert.True(score > 99m);
    }

    [Fact]
    public void Compare_DifferentSchemas_ScoresBelowMaximum()
    {
        decimal score = Compare(PlainSchema, DifferentSchema);

        Assert.True(score < SimilarityResult.MaximumScore);
    }

    [Fact]
    public void Fingerprint_NonBmpObjectKeys_SortsByCodePointNotUtf16Unit()
    {
        // Python's sorted() orders U+FFFD before U+1F600; UTF-16 ordinal order
        // would put the emoji's high surrogate (0xD83D) first. The golden
        // vectors contain no non-BMP keys, so this vector was generated with the
        // Python reference separately.
        string raw = """{"properties":{"\uFFFD":{"type":"string"},"\uD83D\uDE00":{"type":"string"}}}""";

        Assert.Equal(
            "pSsyPHTim-4:BbJGS5t1LZ3tzQSeVyclVXYkVd2qWNqahp1B0PotCwS_XNwK4FmEz2ytfblpB5k0Zt_j4nJEzlryLfQ84ti2CUXC",
            Fingerprint(raw).Representation);
    }

    [Fact]
    public void Fingerprint_EmptyInput_ReturnsEmptyInputFailure()
    {
        FingerprintResult result = new CompactFingerprinter()
            .Fingerprint(new JsonSchemaDocument("   "));

        Assert.False(result.IsSuccess);
        Assert.Equal(SchemaInputError.EmptyInput, result.Error);
    }

    private static Fingerprint Fingerprint(string rawJson)
    {
        FingerprintResult result = new CompactFingerprinter()
            .Fingerprint(new JsonSchemaDocument(rawJson));
        Assert.True(result.IsSuccess);
        return result.Fingerprint!;
    }

    private static decimal Compare(string leftJson, string rightJson)
    {
        SimilarityResult result = new CompactSimilarityComparer()
            .Compare(Fingerprint(leftJson), Fingerprint(rightJson));
        Assert.True(result.IsSuccess);
        return result.Score!.Value;
    }
}
