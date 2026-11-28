using JsonSchemaSimilarity.Blaze;
using JsonSchemaSimilarity.Blaze.Tests.Fakes;
using JsonSchemaSimilarity.Core.Algorithms;
using JsonSchemaSimilarity.Core.Contracts;
using Xunit;

namespace JsonSchemaSimilarity.Blaze.Tests;

// End-to-end test of the decorator: the schema text goes through the
// canonicalizer (with a fake process runner returning a saved canonical file)
// and then through the MinHash worked example from Core. The fixture canonical
// files come from the Blaze commit a5a019a (see Fixtures/README.md). The tests
// assert success and determinism only. They do not assert similarity scores,
// because those would be research results.
public class CanonicalizingFingerprinterEndToEndTests
{
    public static TheoryData<string> Fixtures { get; } = new()
    {
        "01-basic",
        "21-draft04",
        "27-d04-shared-ref",
    };

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Fingerprint_CanonicalFixtureFromOldBlazeCommit_IsSuccessfulAndDeterministic(string fixtureName)
    {
        string schemaJson = TestFixtures.Read(fixtureName + ".json");
        string canonicalJson = TestFixtures.Read(fixtureName + ".canonical.json");

        var runner = new FakeProcessRunner { ExitCode = 0, StandardOutput = canonicalJson + "\n" };
        var options = new BlazeCanonicalizerOptions
        {
            ExecutablePath = "canonicalize",
            BlazeCommit = "a5a019aa49139e7cd21accd52ad2c65f66afff16",
        };
        var fingerprinter = new CanonicalizingFingerprinter(
            new BlazeCanonicalizer(runner, options),
            new MinHashFingerprinter(numPermutations: 64));
        var document = new JsonSchemaDocument(schemaJson);

        FingerprintResult first = fingerprinter.Fingerprint(document);
        FingerprintResult second = fingerprinter.Fingerprint(document);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.NotNull(first.Fingerprint);
        Assert.NotNull(second.Fingerprint);
        Assert.Equal(first.Fingerprint.Representation, second.Fingerprint.Representation);
    }
}
