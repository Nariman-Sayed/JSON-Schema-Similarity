using System.Net;
using System.Net.Http.Json;
using System.Text;
using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Core.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace JsonSchemaSimilarity.Api.Tests;

public class AlgorithmSelectionIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string SchemaA = """{"type":"object"}""";
    private const string SchemaB = """{"type":"array"}""";

    private const string FingerprintRoute = "/api/similarity/fingerprint";
    private const string CompareRoute = "/api/similarity/compare";

    private const string ProblemJsonMediaType = "application/problem+json";

    private readonly WebApplicationFactory<Program> _factory;

    public AlgorithmSelectionIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static WebApplicationFactory<Program> CreateFactory(Action<IServiceCollection> configure) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(configure));

    [Fact]
    public async Task Fingerprint_WithoutAlgorithm_BehavesAsBefore()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body = await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.NotNull(body);
        Assert.StartsWith("fake-fnv1a:", body!.Representation);
    }

    [Fact]
    public async Task Compare_WithoutAlgorithm_BehavesAsBefore()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareSchemasResponse? body = await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.NotNull(body);
        Assert.InRange(body!.Score, SimilarityResult.MinimumScore, SimilarityResult.MaximumScore);
    }

    [Fact]
    public async Task Fingerprint_RawJsonWithAlgorithmFake_Works()
    {
        HttpClient client = _factory.CreateClient();

        using var content = new StringContent(
            """{"schema":"{\"type\":\"object\"}","algorithm":"fake"}""",
            Encoding.UTF8,
            "application/json");

        HttpResponseMessage response = await client.PostAsync(FingerprintRoute, content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body = await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.NotNull(body);
        Assert.StartsWith("fake-fnv1a:", body!.Representation);
    }

    [Fact]
    public async Task Fingerprint_AlgorithmFake_SameAsNoAlgorithm()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage without = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA));

        HttpResponseMessage with = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA, "fake"));

        Assert.Equal(HttpStatusCode.OK, without.StatusCode);
        Assert.Equal(HttpStatusCode.OK, with.StatusCode);

        FingerprintSchemaResponse? withoutBody = await without.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        FingerprintSchemaResponse? withBody = await with.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.Equal(withoutBody!.Representation, withBody!.Representation);
    }

    [Fact]
    public async Task Fingerprint_CompactAlgorithm_Returns100CharacterRepresentation()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA, "compact"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body = await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.NotNull(body);
        Assert.Equal(100, body!.Representation.Length);
        Assert.Contains(':', body.Representation);
    }

    [Fact]
    public async Task Compare_CompactAlgorithm_IdenticalSchemaScoresMaximum()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaA, "compact"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareSchemasResponse? body = await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.NotNull(body);
        Assert.Equal(SimilarityResult.MaximumScore, body!.Score);
    }

    [Fact]
    public async Task Fingerprint_AlgorithmCaseInsensitiveFake_Works()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA, "FAKE"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body = await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.NotNull(body);
        Assert.StartsWith("fake-fnv1a:", body!.Representation);
    }

    [Fact]
    public async Task Compare_AlgorithmFake_SameAsNoAlgorithm()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage without = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB));

        HttpResponseMessage with = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB, "fake"));

        Assert.Equal(HttpStatusCode.OK, without.StatusCode);
        Assert.Equal(HttpStatusCode.OK, with.StatusCode);

        CompareSchemasResponse? withoutBody = await without.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        CompareSchemasResponse? withBody = await with.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.Equal(withoutBody!.Score, withBody!.Score);
    }

    [Theory]
    [InlineData(FingerprintRoute)]
    [InlineData(CompareRoute)]
    public async Task UnknownAlgorithm_ReturnsBadRequestProblemDetails(string route)
    {
        HttpClient client = _factory.CreateClient();

        object payload = route == FingerprintRoute
            ? new { schema = SchemaA, algorithm = "nope" }
            : new { leftSchema = SchemaA, rightSchema = SchemaB, algorithm = "nope" };

        HttpResponseMessage response = await client.PostAsJsonAsync(route, payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.BadRequest, problem!.Status);
        Assert.Equal("Unknown algorithm", problem.Title);
        Assert.Contains("nope", problem.Detail);
        Assert.Contains("fake", problem.Detail);
    }

    [Fact]
    public async Task Fingerprint_UnknownAlgorithm_DetailMentionsAvailableNames()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new { schema = SchemaA, algorithm = "nope" });

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains("Available algorithms:", problem!.Detail);
    }

    [Fact]
    public async Task Fingerprint_TestOnlyAlgorithm_ReturnsStubOutput()
    {
        var stubFingerprint = FingerprintResult.Success(new StubFingerprint("test-only-token"));
        using WebApplicationFactory<Program> factory = CreateFactory(services =>
        {
            services.AddSingleton<AlgorithmRegistry>(sp =>
            {
                AlgorithmRegistry registry = new AlgorithmRegistry(
                    sp.GetRequiredService<IFingerprinter>(),
                    sp.GetRequiredService<ISimilarityComparer>());
                registry.Register(
                    "test-only",
                    new StubFingerprinter(stubFingerprint),
                    new StubSimilarityComparer(SimilarityResult.Success(42m)));
                return registry;
            });
        });
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA, "test-only"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body = await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.Equal("test-only-token", body!.Representation);
    }

    [Fact]
    public async Task Compare_TestOnlyAlgorithm_UsesMatchingComparerReturning42()
    {
        var stubFingerprint = FingerprintResult.Success(new StubFingerprint("test-only-token"));
        using WebApplicationFactory<Program> factory = CreateFactory(services =>
        {
            services.AddSingleton<AlgorithmRegistry>(sp =>
            {
                AlgorithmRegistry registry = new AlgorithmRegistry(
                    sp.GetRequiredService<IFingerprinter>(),
                    sp.GetRequiredService<ISimilarityComparer>());
                registry.Register(
                    "test-only",
                    new StubFingerprinter(stubFingerprint),
                    new StubSimilarityComparer(SimilarityResult.Success(42m)));
                return registry;
            });
        });
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB, "test-only"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareSchemasResponse? body = await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.Equal(42m, body!.Score);
    }

    [Fact]
    public async Task Compare_DefaultAlgorithm_StillReturns0Or100()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareSchemasResponse? body = await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.True(body!.Score == 0m || body.Score == 100m);
    }

    [Fact]
    public async Task Compare_TestOnlyUnknownCaseInsensitive()
    {
        // "TEST-ONLY" should resolve case-insensitively when registered.
        var stubFingerprint = FingerprintResult.Success(new StubFingerprint("test-only-token"));
        using WebApplicationFactory<Program> factory = CreateFactory(services =>
        {
            services.AddSingleton<AlgorithmRegistry>(sp =>
            {
                AlgorithmRegistry registry = new AlgorithmRegistry(
                    sp.GetRequiredService<IFingerprinter>(),
                    sp.GetRequiredService<ISimilarityComparer>());
                registry.Register(
                    "test-only",
                    new StubFingerprinter(stubFingerprint),
                    new StubSimilarityComparer(SimilarityResult.Success(42m)));
                return registry;
            });
        });
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB, "TEST-ONLY"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareSchemasResponse? body = await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.Equal(42m, body!.Score);
    }
}