using JsonSchemaSimilarity.Blaze;
using JsonSchemaSimilarity.Blaze.Tests.Fakes;
using Xunit;

namespace JsonSchemaSimilarity.Blaze.Tests;

public class BlazeCanonicalizerTests
{
    private const string TestCommit = "a5a019aa49139e7cd21accd52ad2c65f66afff16";

    private const string Draft3Schema = """
        {
          "$schema": "http://json-schema.org/draft-03/schema#",
          "type": "object",
          "properties": {
            "name": { "type": "string" }
          }
        }
        """;

    private static BlazeCanonicalizerOptions DefaultOptions() => new()
    {
        ExecutablePath = "canonicalize",
        BlazeCommit = TestCommit,
    };

    [Fact]
    public void Canonicalize_SupportedDraft_ReturnsCanonicalTextDetectedSchemaAndCommit()
    {
        var runner = new FakeProcessRunner { ExitCode = 0, StandardOutput = "{\n  \"canonical\": true\n}\n" };
        var options = DefaultOptions();
        var canonicalizer = new BlazeCanonicalizer(runner, options);

        BlazeCanonicalizationResult result = canonicalizer.Canonicalize(Draft3Schema);

        Assert.Equal("{\n  \"canonical\": true\n}", result.CanonicalJson);
        Assert.Equal("http://json-schema.org/draft-03/schema#", result.DetectedSchema);
        Assert.Equal(TestCommit, result.BlazeCommit);
        var (schemaJson, passedOptions) = Assert.Single(runner.Calls);
        Assert.Equal(Draft3Schema, schemaJson);
        Assert.Same(options, passedOptions);
    }

    [Fact]
    public void Canonicalize_NullSchemaText_ThrowsArgumentNullException()
    {
        var canonicalizer = new BlazeCanonicalizer(new FakeProcessRunner(), DefaultOptions());

        Assert.Throws<ArgumentNullException>(() => canonicalizer.Canonicalize(null!));
    }

    [Fact]
    public void Canonicalize_WhitespaceSchemaText_ThrowsInvalidSchemaException()
    {
        var canonicalizer = new BlazeCanonicalizer(new FakeProcessRunner(), DefaultOptions());

        var exception = Assert.Throws<InvalidSchemaException>(() => canonicalizer.Canonicalize("   "));

        Assert.Contains("JSON", exception.Message);
    }

    [Fact]
    public void Canonicalize_TextThatIsNotJson_ThrowsInvalidSchemaException()
    {
        var canonicalizer = new BlazeCanonicalizer(new FakeProcessRunner(), DefaultOptions());

        var exception = Assert.Throws<InvalidSchemaException>(() => canonicalizer.Canonicalize("{ not json }"));

        Assert.Contains("not valid JSON", exception.Message);
    }

    [Theory]
    [InlineData("[1, 2, 3]")]
    [InlineData("\"just a string\"")]
    [InlineData("42")]
    [InlineData("null")]
    public void Canonicalize_RootIsNotAJsonObject_ThrowsInvalidSchemaException(string schemaJson)
    {
        var runner = new FakeProcessRunner();
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());

        var exception = Assert.Throws<InvalidSchemaException>(() => canonicalizer.Canonicalize(schemaJson));

        Assert.Contains("not a JSON object", exception.Message);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public void Canonicalize_MissingSchemaMember_ThrowsUnsupportedDraftException()
    {
        var runner = new FakeProcessRunner();
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());

        var exception = Assert.Throws<UnsupportedDraftException>(
            () => canonicalizer.Canonicalize("{ \"type\": \"object\" }"));

        Assert.Null(exception.DetectedSchema);
        Assert.Contains("$schema", exception.Message);
        Assert.Contains("does not declare", exception.Message);
        Assert.Contains("draft-03", exception.Message);
        Assert.Contains("draft-04", exception.Message);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public void Canonicalize_NonStringSchemaMember_IsTreatedAsMissing()
    {
        var runner = new FakeProcessRunner();
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());

        var exception = Assert.Throws<UnsupportedDraftException>(
            () => canonicalizer.Canonicalize("{ \"$schema\": 3 }"));

        Assert.Null(exception.DetectedSchema);
        Assert.Contains("does not declare", exception.Message);
        Assert.Empty(runner.Calls);
    }

    [Theory]
    [InlineData("http://example.com/schema")]
    [InlineData("http://json-schema.org/draft-05/schema#")]
    [InlineData("https://json-schema.org/draft/next/schema")]
    public void Canonicalize_UnsupportedDraft_ThrowsUnsupportedDraftExceptionWithDetectedValueAndSupportedList(string schemaUri)
    {
        var runner = new FakeProcessRunner();
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());
        string schema = $$"""{ "$schema": "{{schemaUri}}", "type": "object" }""";

        var exception = Assert.Throws<UnsupportedDraftException>(() => canonicalizer.Canonicalize(schema));

        Assert.Equal(schemaUri, exception.DetectedSchema);
        Assert.Contains(schemaUri, exception.Message);
        Assert.Contains("draft-03", exception.Message);
        Assert.Contains("draft-04", exception.Message);
        Assert.Empty(runner.Calls);
    }

    [Theory]
    [InlineData("http://json-schema.org/draft-03/schema#")]
    [InlineData("http://json-schema.org/draft-04/schema")]
    [InlineData("https://json-schema.org/draft-03/schema")]
    [InlineData("https://json-schema.org/draft-04/schema#")]
    public void Canonicalize_DraftUriVariations_AreAccepted(string schemaUri)
    {
        var runner = new FakeProcessRunner { ExitCode = 0, StandardOutput = "{}" };
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());
        string schema = $$"""{ "$schema": "{{schemaUri}}", "type": "object" }""";

        BlazeCanonicalizationResult result = canonicalizer.Canonicalize(schema);

        Assert.Equal(schemaUri, result.DetectedSchema);
    }

    [Theory]
    [InlineData("http://json-schema.org/draft-06/schema#")]
    [InlineData("http://json-schema.org/draft-07/schema")]
    [InlineData("https://json-schema.org/draft/2019-09/schema")]
    [InlineData("https://json-schema.org/draft/2020-12/schema#")]
    public void Canonicalize_DraftsObservedInTheVerificationRun_AreAccepted(string schemaUri)
    {
        var runner = new FakeProcessRunner { ExitCode = 0, StandardOutput = "{}" };
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());
        string schema = $$"""{ "$schema": "{{schemaUri}}", "type": "object" }""";

        BlazeCanonicalizationResult result = canonicalizer.Canonicalize(schema);

        Assert.Equal(schemaUri, result.DetectedSchema);
        Assert.Single(runner.Calls);
    }

    [Fact]
    public void Canonicalize_SupportedDraftsListedWithTrailingHash_AcceptsSchemaWithoutHash()
    {
        var runner = new FakeProcessRunner { ExitCode = 0, StandardOutput = "{}" };
        var options = DefaultOptions();
        options.SupportedDrafts = new[] { "http://json-schema.org/draft-04/schema#" };
        var canonicalizer = new BlazeCanonicalizer(runner, options);

        BlazeCanonicalizationResult result =
            canonicalizer.Canonicalize("""{ "$schema": "http://json-schema.org/draft-04/schema" }""");

        Assert.Equal("http://json-schema.org/draft-04/schema", result.DetectedSchema);
    }

    [Fact]
    public void Canonicalize_NoSupportedDraftsConfigured_ThrowsUnsupportedDraftException()
    {
        var options = DefaultOptions();
        options.SupportedDrafts = null!;
        var canonicalizer = new BlazeCanonicalizer(new FakeProcessRunner(), options);

        var exception = Assert.Throws<UnsupportedDraftException>(() => canonicalizer.Canonicalize(Draft3Schema));

        Assert.Contains("(none)", exception.Message);
    }

    [Fact]
    public void Canonicalize_NonZeroExitCode_ThrowsBlazeFailedExceptionWithExitCodeAndStandardError()
    {
        var runner = new FakeProcessRunner { ExitCode = 2, StandardError = "error: cannot parse schema" };
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());

        var exception = Assert.Throws<BlazeFailedException>(() => canonicalizer.Canonicalize(Draft3Schema));

        Assert.Equal(2, exception.ExitCode);
        Assert.Equal("error: cannot parse schema", exception.StandardError);
        Assert.Contains("2", exception.Message);
        Assert.Contains("cannot parse schema", exception.Message);
    }

    [Fact]
    public void Canonicalize_MissingExecutablePath_ThrowsBlazeNotFoundException()
    {
        var runner = new FakeProcessRunner();
        var canonicalizer = new BlazeCanonicalizer(runner, new BlazeCanonicalizerOptions());

        var exception = Assert.Throws<BlazeNotFoundException>(() => canonicalizer.Canonicalize(Draft3Schema));

        Assert.Contains("not configured", exception.Message);
        Assert.Empty(runner.Calls);
    }

    [Fact]
    public void Canonicalize_RunnerReportsMissingExecutable_ThrowsBlazeNotFoundException()
    {
        var runner = new FakeProcessRunner
        {
            ExceptionToThrow = new BlazeNotFoundException("missing-binary"),
        };
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());

        var exception = Assert.Throws<BlazeNotFoundException>(() => canonicalizer.Canonicalize(Draft3Schema));

        Assert.Contains("missing-binary", exception.Message);
    }

    [Fact]
    public void Canonicalize_RunnerTimesOut_ThrowsBlazeTimeoutException()
    {
        var runner = new FakeProcessRunner
        {
            ExceptionToThrow = new BlazeTimeoutException(TimeSpan.FromSeconds(30)),
        };
        var canonicalizer = new BlazeCanonicalizer(runner, DefaultOptions());

        var exception = Assert.Throws<BlazeTimeoutException>(() => canonicalizer.Canonicalize(Draft3Schema));

        Assert.Equal(TimeSpan.FromSeconds(30), exception.Timeout);
        Assert.Contains("30", exception.Message);
    }

    [Fact]
    public void Canonicalize_NonPositiveTimeout_ThrowsArgumentOutOfRangeException()
    {
        var options = DefaultOptions();
        options.Timeout = TimeSpan.Zero;
        var canonicalizer = new BlazeCanonicalizer(new FakeProcessRunner(), options);

        Assert.Throws<ArgumentOutOfRangeException>(() => canonicalizer.Canonicalize(Draft3Schema));
    }

    [Theory]
    [InlineData(typeof(UnsupportedDraftException))]
    [InlineData(typeof(InvalidSchemaException))]
    [InlineData(typeof(BlazeNotFoundException))]
    [InlineData(typeof(BlazeFailedException))]
    [InlineData(typeof(BlazeTimeoutException))]
    public void TypedExceptions_DeriveFromBlazeException(Type exceptionType)
    {
        Assert.True(typeof(BlazeException).IsAssignableFrom(exceptionType));
    }
}
