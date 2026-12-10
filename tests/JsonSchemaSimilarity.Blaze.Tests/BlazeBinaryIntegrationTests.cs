using JsonSchemaSimilarity.Blaze;
using Xunit;

namespace JsonSchemaSimilarity.Blaze.Tests;

// xunit 2.9.3 does not include a dynamic skip feature (Skip.If arrives with
// xunit v3), and no skip package was added to this test project. The test is
// therefore marked with a Trait and returns immediately when the environment
// variable JSS_BLAZE_PATH is not set. Set JSS_BLAZE_PATH to the path of the
// Blaze canonicalize binary to run this test against the real tool.
public class BlazeBinaryIntegrationTests
{
    [Fact]
    [Trait("RequiresBlazeBinary", "true")]
    public void Canonicalize_RealBinary_ReturnsDeterministicCanonicalText()
    {
        string? executablePath = Environment.GetEnvironmentVariable("JSS_BLAZE_PATH");
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            return;
        }

        Assert.True(File.Exists(executablePath), $"JSS_BLAZE_PATH does not point to an existing file: {executablePath}");

        var canonicalizer = new BlazeCanonicalizer(new ProcessRunner(), new BlazeCanonicalizerOptions
        {
            ExecutablePath = executablePath,
        });
        string schemaJson = TestFixtures.Read("01-basic.json");

        BlazeCanonicalizationResult first = canonicalizer.Canonicalize(schemaJson);
        BlazeCanonicalizationResult second = canonicalizer.Canonicalize(schemaJson);

        Assert.Equal("http://json-schema.org/draft-03/schema#", first.DetectedSchema);
        Assert.NotEmpty(first.CanonicalJson);
        Assert.Equal(first.CanonicalJson, second.CanonicalJson);
    }
}
