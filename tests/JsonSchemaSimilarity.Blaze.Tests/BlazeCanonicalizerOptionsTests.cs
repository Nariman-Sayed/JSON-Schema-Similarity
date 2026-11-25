using JsonSchemaSimilarity.Blaze;
using Xunit;

namespace JsonSchemaSimilarity.Blaze.Tests;

public class BlazeCanonicalizerOptionsTests
{
    [Fact]
    public void Defaults_HoldTheRunAllShCommandShapeDraft3And4And30SecondTimeout()
    {
        var options = new BlazeCanonicalizerOptions();

        Assert.Equal(string.Empty, options.ExecutablePath);
        Assert.Equal("{input}", options.Arguments);
        Assert.Equal(TimeSpan.FromSeconds(30), options.Timeout);
        Assert.Null(options.BlazeCommit);
        Assert.Equal(2, options.SupportedDrafts.Count);
        Assert.Contains("http://json-schema.org/draft-03/schema", options.SupportedDrafts);
        Assert.Contains("http://json-schema.org/draft-04/schema", options.SupportedDrafts);
    }

    [Fact]
    public void SupportedDrafts_SetToNull_BecomesEmptyList()
    {
        var options = new BlazeCanonicalizerOptions { SupportedDrafts = null! };

        Assert.Empty(options.SupportedDrafts);
    }
}
