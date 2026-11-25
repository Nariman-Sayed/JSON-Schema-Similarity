using System.Globalization;
using System.Text;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Tests.Contracts;

/// <summary>
/// Optional contract tests for a compact fingerprint representation: for a
/// corpus of schemas, the textual representation stays within 100 characters.
/// </summary>
/// <remarks>
/// This is an OPTIONAL expectation, stricter than
/// <see cref="FingerprinterContractTests"/>. The base fingerprinter contract
/// tests require a non-empty representation; these tests additionally require
/// that the representation of every schema in a fixed corpus stays at or below
/// 100 characters. An implementation joins these tests only if its owner wants
/// that property; see docs/adding-an-algorithm.md, section 7.
///
/// The length is measured as <c>string.Length</c>, which counts UTF-16 code
/// units over the whole string. Every corpus schema avoids surrogate pairs, so
/// for this corpus the count equals the number of characters.
///
/// To test an implementation, derive a small sealed subclass that overrides
/// <see cref="CreateFingerprinter"/>; see
/// <see cref="FakeCompactFingerprintContractTests"/>.
/// </remarks>
public abstract class CompactFingerprintContractTests
{
    /// <summary>The largest permitted representation length, in characters.</summary>
    public const int MaximumRepresentationLength = 100;

    private const string CompactObjectSchema = """{"type":"object"}""";
    private const string EmptyObjectSchema = "{}";
    private const string NonAsciiPropertyNamesSchema =
        """{"type":"object","properties":{"prénom":{"type":"string"},"имя":{"type":"string"},"名前":{"type":"string"}}}""";

    private const int ManyPropertyCount = 300;

    // Each wrap adds two levels of JSON object depth (the wrapper object and
    // its "properties" object). 30 wraps give JSON depth 61, which stays within
    // the 64 level document depth limit that implementations parsing with
    // System.Text.Json defaults enforce; a deeper corpus would turn these tests
    // into a parser depth test instead of a representation length test.
    private const int NestingDepth = 30;

    /// <summary>Creates the fingerprinter under test.</summary>
    protected abstract IFingerprinter CreateFingerprinter();

    /// <summary>
    /// The corpus of schema texts that the representation length rule is
    /// checked against. Two schemas are literal constants; three are built in
    /// code so that their sizes stay visible next to the rule they exercise.
    /// </summary>
    public static TheoryData<string> Corpus => new()
    {
        CompactObjectSchema,
        EmptyObjectSchema,
        BuildManyPropertiesSchema(),
        BuildDeeplyNestedSchema(),
        NonAsciiPropertyNamesSchema,
    };

    [Theory]
    [MemberData(nameof(Corpus))]
    public void Fingerprint_CorpusSchemas_RepresentationIsAtMost100Characters(string rawJson)
    {
        IFingerprinter fingerprinter = CreateFingerprinter();

        FingerprintResult result = fingerprinter.Fingerprint(new JsonSchemaDocument(rawJson));

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.NotNull(result.Fingerprint);
        Assert.True(result.Fingerprint!.Representation.Length <= MaximumRepresentationLength);
    }

    private static string BuildManyPropertiesSchema()
    {
        var builder = new StringBuilder();
        builder.Append("{\"type\":\"object\",\"properties\":{");
        for (int i = 0; i < ManyPropertyCount; i++)
        {
            if (i > 0)
            {
                builder.Append(',');
            }

            builder.Append(CultureInfo.InvariantCulture, $"\"property{i:000}\":{{\"type\":\"string\"}}");
        }

        builder.Append("}}");
        return builder.ToString();
    }

    private static string BuildDeeplyNestedSchema()
    {
        string schema = "{\"type\":\"string\"}";
        for (int i = 0; i < NestingDepth; i++)
        {
            schema = string.Create(
                CultureInfo.InvariantCulture,
                $"{{\"type\":\"object\",\"properties\":{{\"level{i:00}\":{schema}}}}}");
        }

        return schema;
    }
}
