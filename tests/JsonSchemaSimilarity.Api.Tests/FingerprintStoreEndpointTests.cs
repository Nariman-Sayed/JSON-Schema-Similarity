using System.Net;
using System.Net.Http.Json;
using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Core.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace JsonSchemaSimilarity.Api.Tests;

public class FingerprintStoreEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string StoreRoute = "/api/similarity/fingerprints";
    private const string CompareRoute = "/api/similarity/fingerprints/compare";
    private const string SchemaA = """{"type":"object"}""";
    private const string SchemaB = """{"type":"array"}""";

    private readonly WebApplicationFactory<Program> _factory;

    public FingerprintStoreEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Post_NonEmptySchema_ReturnsCreatedWithLocationAndEntry()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            StoreRoute,
            new FingerprintSchemaRequest(SchemaA));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        StoredFingerprintResponse? body =
            await response.Content.ReadFromJsonAsync<StoredFingerprintResponse>();
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body!.Id);
        Assert.Equal("fake", body.Algorithm);
        Assert.False(string.IsNullOrWhiteSpace(body.Representation));
        Assert.NotEqual(default, body.CreatedUtc);
        Assert.Equal($"/api/similarity/fingerprints/{body.Id}", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Get_StoredId_ReturnsSameEntry()
    {
        HttpClient client = _factory.CreateClient();
        StoredFingerprintResponse created = await CreateAsync(client, SchemaA);

        HttpResponseMessage response = await client.GetAsync($"{StoreRoute}/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        StoredFingerprintResponse? body =
            await response.Content.ReadFromJsonAsync<StoredFingerprintResponse>();
        Assert.Equal(created, body);
    }

    [Fact]
    public async Task Delete_StoredId_ReturnsNoContentAndRemovesEntry()
    {
        HttpClient client = _factory.CreateClient();
        StoredFingerprintResponse created = await CreateAsync(client, SchemaA);

        HttpResponseMessage delete = await client.DeleteAsync($"{StoreRoute}/{created.Id}");
        HttpResponseMessage get = await client.GetAsync($"{StoreRoute}/{created.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Post_Twice_CreatesSeparateEntries()
    {
        HttpClient client = _factory.CreateClient();

        StoredFingerprintResponse first = await CreateAsync(client, SchemaA);
        StoredFingerprintResponse second = await CreateAsync(client, SchemaA);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public async Task Compare_TwoStoredIds_ReturnsScoreAndAlgorithm()
    {
        HttpClient client = _factory.CreateClient();
        StoredFingerprintResponse left = await CreateAsync(client, SchemaA);
        StoredFingerprintResponse right = await CreateAsync(client, SchemaB);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareStoredFingerprintsRequest(left.Id, right.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareStoredFingerprintsResponse? body =
            await response.Content.ReadFromJsonAsync<CompareStoredFingerprintsResponse>();
        Assert.NotNull(body);
        Assert.InRange(
            body!.Score,
            SimilarityResult.MinimumScore,
            SimilarityResult.MaximumScore);
        Assert.Equal("fake", body.Algorithm);
    }

    [Fact]
    public async Task Get_UnknownId_ReturnsNotFoundProblemDetails()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync($"{StoreRoute}/{Guid.NewGuid()}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Fingerprint not found");
    }

    [Fact]
    public async Task Get_MalformedId_ReturnsNotFound()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync($"{StoreRoute}/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.DeleteAsync($"{StoreRoute}/{Guid.NewGuid()}");

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Fingerprint not found");
    }

    [Fact]
    public async Task Compare_UnknownId_ReturnsNotFound()
    {
        HttpClient client = _factory.CreateClient();
        StoredFingerprintResponse left = await CreateAsync(client, SchemaA);

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareStoredFingerprintsRequest(left.Id, Guid.NewGuid()));

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "Fingerprint not found");
    }

    [Fact]
    public async Task Compare_DifferentAlgorithms_ReturnsUnprocessableEntityNamingBoth()
    {
        using WebApplicationFactory<Program> factory = CreateFactoryWithTestAlgorithm();
        HttpClient client = factory.CreateClient();

        StoredFingerprintResponse fakeEntry = await CreateAsync(client, SchemaA, "fake");
        StoredFingerprintResponse testOnlyEntry = await CreateAsync(client, SchemaA, "test-only");

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareStoredFingerprintsRequest(fakeEntry.Id, testOnlyEntry.Id));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Incompatible fingerprints", problem!.Title);
        Assert.Contains("fake", problem.Detail);
        Assert.Contains("test-only", problem.Detail);
    }

    [Fact]
    public async Task Post_WhenStoreIsFull_ReturnsServiceUnavailable()
    {
        using WebApplicationFactory<Program> factory = CreateFactoryWithLimits(maxEntries: 1);
        HttpClient client = factory.CreateClient();

        await CreateAsync(client, SchemaA);
        HttpResponseMessage response = await client.PostAsJsonAsync(
            StoreRoute,
            new FingerprintSchemaRequest(SchemaB));

        await AssertProblemAsync(
            response,
            HttpStatusCode.ServiceUnavailable,
            "Fingerprint store is full");
    }

    [Fact]
    public async Task Post_WhenEntryIsTooLarge_ReturnsPayloadTooLarge()
    {
        using WebApplicationFactory<Program> factory = CreateFactoryWithLimits(maxEntryBytes: 5);
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            StoreRoute,
            new FingerprintSchemaRequest(SchemaA));

        await AssertProblemAsync(
            response,
            HttpStatusCode.RequestEntityTooLarge,
            "Fingerprint too large");
    }

    private static async Task<StoredFingerprintResponse> CreateAsync(
        HttpClient client,
        string schema,
        string? algorithm = null)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(
            StoreRoute,
            new FingerprintSchemaRequest(schema, algorithm));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        StoredFingerprintResponse? body =
            await response.Content.ReadFromJsonAsync<StoredFingerprintResponse>();
        Assert.NotNull(body);
        return body!;
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string title)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(title, problem!.Title);
    }

    private static WebApplicationFactory<Program> CreateFactoryWithTestAlgorithm() =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddSingleton<AlgorithmRegistry>(sp =>
                {
                    AlgorithmRegistry registry = new AlgorithmRegistry(
                        sp.GetRequiredService<IFingerprinter>(),
                        sp.GetRequiredService<ISimilarityComparer>());
                    registry.Register(
                        "test-only",
                        new StubFingerprinter(
                            FingerprintResult.Success(new StubFingerprint("test-only-token"))),
                        new StubSimilarityComparer(SimilarityResult.Success(42m)));
                    return registry;
                })));

    private static WebApplicationFactory<Program> CreateFactoryWithLimits(
        int? maxEntries = null,
        long? maxEntryBytes = null) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.Configure<FingerprintStoreOptions>(options =>
                {
                    if (maxEntries is not null)
                    {
                        options.MaxEntries = maxEntries.Value;
                    }

                    if (maxEntryBytes is not null)
                    {
                        options.MaxEntryBytes = maxEntryBytes.Value;
                    }
                })));
}
