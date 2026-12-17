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

public class ListAlgorithmsEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string SchemaA = """{"type":"object"}""";

    private const string AlgorithmsRoute = "/api/similarity/algorithms";
    private const string FingerprintRoute = "/api/similarity/fingerprint";

    private const string ProblemJsonMediaType = "application/problem+json";

    private readonly WebApplicationFactory<Program> _factory;

    public ListAlgorithmsEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_DefaultSetup_ReturnsOkWithDefaultAndAlgorithms()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(AlgorithmsRoute);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        ListAlgorithmsResponse? body =
            await response.Content.ReadFromJsonAsync<ListAlgorithmsResponse>();
        Assert.NotNull(body);
        Assert.Equal("fake", body!.Default);
        Assert.Equal(new[] { "compact", "fake", "minhash" }, body.Algorithms);
    }

    [Fact]
    public async Task Get_WithExtraAlgorithm_ReturnsSortedListContainingBoth()
    {
        using WebApplicationFactory<Program> factory = CreateFactoryWithAlgorithms("test-only");
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(AlgorithmsRoute);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        ListAlgorithmsResponse? body =
            await response.Content.ReadFromJsonAsync<ListAlgorithmsResponse>();
        Assert.NotNull(body);
        Assert.Equal("fake", body!.Default);
        Assert.Equal(new[] { "fake", "test-only" }, body.Algorithms);
    }

    [Fact]
    public async Task Get_RegistrationOrder_DoesNotAffectOutputOrder()
    {
        // "alpha-test-only" sorts before "fake"; registering it last must not
        // change the order of the response.
        using WebApplicationFactory<Program> factory =
            CreateFactoryWithAlgorithms("test-only", "alpha-test-only");
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(AlgorithmsRoute);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        ListAlgorithmsResponse? body =
            await response.Content.ReadFromJsonAsync<ListAlgorithmsResponse>();
        Assert.NotNull(body);
        Assert.Equal(new[] { "alpha-test-only", "fake", "test-only" }, body!.Algorithms);
    }

    [Fact]
    public async Task UnknownAlgorithm_DetailListsNamesInTheSameSortedOrder()
    {
        using WebApplicationFactory<Program> factory =
            CreateFactoryWithAlgorithms("test-only", "alpha-test-only");
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new { schema = SchemaA, algorithm = "nope" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Unknown algorithm", problem!.Title);
        Assert.Equal(
            "Unknown algorithm 'nope'. Available algorithms: alpha-test-only, fake, test-only.",
            problem.Detail);
    }

    [Fact]
    public async Task Post_OnAlgorithmsRoute_ReturnsMethodNotAllowedProblemDetails()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(AlgorithmsRoute, new { });

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.Equal(ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.MethodNotAllowed, problem!.Status);
    }

    private static WebApplicationFactory<Program> CreateFactoryWithAlgorithms(params string[] names) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddSingleton<AlgorithmRegistry>(sp =>
                {
                    AlgorithmRegistry registry = new AlgorithmRegistry(
                        sp.GetRequiredService<IFingerprinter>(),
                        sp.GetRequiredService<ISimilarityComparer>());
                    foreach (string name in names)
                    {
                        registry.Register(
                            name,
                            new StubFingerprinter(
                                FingerprintResult.Success(new StubFingerprint($"{name}-token"))),
                            new StubSimilarityComparer(SimilarityResult.Success(42m)));
                    }

                    return registry;
                })));
}
