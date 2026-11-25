using JsonSchemaSimilarity.Blaze;
using Xunit;

namespace JsonSchemaSimilarity.Blaze.Tests;

// These tests cover the checks the real runner makes before starting a
// process. Capturing standard output, applying the timeout, and cleaning up
// the temporary file need a real executable, so they are covered by the
// integration test that runs only when JSS_BLAZE_PATH is set
// (BlazeBinaryIntegrationTests).
public class ProcessRunnerTests
{
    [Fact]
    public void Run_NotConfiguredExecutablePath_ThrowsBlazeNotFoundException()
    {
        var runner = new ProcessRunner();

        var exception = Assert.Throws<BlazeNotFoundException>(() => runner.Run("{ }", new BlazeCanonicalizerOptions()));

        Assert.Contains("not configured", exception.Message);
    }

    [Fact]
    public void Run_ExecutableDoesNotExist_ThrowsBlazeNotFoundException()
    {
        var runner = new ProcessRunner();
        var options = new BlazeCanonicalizerOptions
        {
            ExecutablePath = Path.Combine(Path.GetTempPath(), $"blaze-missing-{Guid.NewGuid():N}", "canonicalize"),
        };

        var exception = Assert.Throws<BlazeNotFoundException>(() => runner.Run("{ }", options));

        Assert.Contains(options.ExecutablePath, exception.Message);
    }

    [Fact]
    public void Run_NonPositiveTimeout_ThrowsArgumentOutOfRangeException()
    {
        var runner = new ProcessRunner();
        var options = new BlazeCanonicalizerOptions
        {
            ExecutablePath = "canonicalize",
            Timeout = TimeSpan.FromSeconds(-1),
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => runner.Run("{ }", options));
    }
}
