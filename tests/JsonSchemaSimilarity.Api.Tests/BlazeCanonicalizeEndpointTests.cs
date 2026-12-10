using System.Net;
using System.Net.Http.Json;
using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Blaze;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace JsonSchemaSimilarity.Api.Tests;

public class BlazeCanonicalizeEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Route = "/api/similarity/canonicalize";
    private const string ProblemJsonMediaType = "application/problem+json";
    private const string SchemaA = """{"$schema":"http://json-schema.org/draft-04/schema","type":"object"}""";

    private readonly WebApplicationFactory<Program> _factory;

    public BlazeCanonicalizeEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static WebApplicationFactory<Program> CreateFactory(IBlazeCanonicalizer canonicalizer) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IBlazeCanonicalizer>();
                services.AddSingleton(canonicalizer);
            }));

    [Fact]
    public async Task Canonicalize_ConfiguredTool_ReturnsCanonicalJson()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(new StubCanonicalizer(
            _ => new BlazeCanonicalizationResult("{\"type\":\"object\"}", "draft-04", "commit")));
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(Route, new CanonicalizeSchemaRequest(SchemaA));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CanonicalizeSchemaResponse? body = await response.Content.ReadFromJsonAsync<CanonicalizeSchemaResponse>();
        Assert.NotNull(body);
        Assert.Equal("{\"type\":\"object\"}", body!.CanonicalJson);
        Assert.Equal("draft-04", body.DetectedSchema);
        Assert.Equal("commit", body.BlazeCommit);
    }

    [Fact]
    public async Task Canonicalize_MissingSchema_ReturnsBadRequest()
    {
        using WebApplicationFactory<Program> factory = CreateFactory(new StubCanonicalizer(
            _ => throw new InvalidOperationException("should not be called")));
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(Route, new CanonicalizeSchemaRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Missing schema", problem!.Title);
    }

    [Theory]
    [MemberData(nameof(FailureCases))]
    public async Task Canonicalize_TypedFailure_MapsToProblemDetails(
        string name,
        Func<BlazeException> exceptionFactory,
        int expectedStatus,
        string expectedTitle)
    {
        using WebApplicationFactory<Program> factory = CreateFactory(new StubCanonicalizer(_ => throw exceptionFactory()));
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(Route, new CanonicalizeSchemaRequest(SchemaA));

        Assert.Equal((HttpStatusCode)expectedStatus, response.StatusCode);
        Assert.Equal(ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(expectedStatus, problem!.Status);
        Assert.Equal(expectedTitle, problem.Title);
        Assert.False(string.IsNullOrWhiteSpace(problem.Detail), $"The {name} case must include a detail.");
    }

    public static TheoryData<string, Func<BlazeException>, int, string> FailureCases => new()
    {
        {
            "invalid schema",
            () => new InvalidSchemaException("The schema text is not valid JSON."),
            StatusCodes.Status400BadRequest,
            "Invalid schema"
        },
        {
            "unsupported draft",
            () => new UnsupportedDraftException("http://example.com/draft", new[] { "http://json-schema.org/draft-04/schema" }),
            StatusCodes.Status422UnprocessableEntity,
            "Unsupported schema draft"
        },
        {
            "not found",
            () => new BlazeNotFoundException(),
            StatusCodes.Status503ServiceUnavailable,
            "Blaze canonicalizer unavailable"
        },
        {
            "timeout",
            () => new BlazeTimeoutException(TimeSpan.FromSeconds(1)),
            StatusCodes.Status504GatewayTimeout,
            "Blaze canonicalizer timed out"
        },
        {
            "process failed",
            () => new BlazeFailedException(2, "something went wrong"),
            StatusCodes.Status502BadGateway,
            "Blaze canonicalizer failed"
        },
    };

    private sealed class StubCanonicalizer(Func<string, BlazeCanonicalizationResult> canonicalize)
        : IBlazeCanonicalizer
    {
        public BlazeCanonicalizationResult Canonicalize(string schemaJson) => canonicalize(schemaJson);
    }
}
