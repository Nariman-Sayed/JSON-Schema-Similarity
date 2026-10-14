using System.Net;
using System.Net.Http.Json;
using System.Text;
using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Core.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace JsonSchemaSimilarity.Api.Tests;

public class SimilarityEndpointsTests
{
    private const string SchemaA = """{"type":"object"}""";
    private const string SchemaB = """{"type":"array"}""";

    private const string FingerprintRoute = "/api/similarity/fingerprint";
    private const string CompareRoute = "/api/similarity/compare";

    private const string ProblemJsonMediaType = "application/problem+json";

    [Fact]
    public async Task Fingerprint_NonEmptySchema_ReturnsOkWithRepresentation()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        FingerprintSchemaResponse? body =
            await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.Representation));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public async Task Fingerprint_BlankSchema_ReturnsBadRequestProblemDetails(string schema)
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(schema));

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fingerprint_MissingSchemaField_ReturnsBadRequest()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new { unrelated = "value" });

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fingerprint_MalformedRequestJson_ReturnsBadRequestProblemDetails()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        using var content = new StringContent("{ not valid json", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync(FingerprintRoute, content);

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fingerprint_UsesRegisteredFingerprinter()
    {
        // The endpoint must depend on the IFingerprinter contract, not on the fake.
        var stubResult = FingerprintResult.Success(new StubFingerprint("stub-token"));
        using WebApplicationFactory<Program> factory = CreateFactory(services =>
            services.AddSingleton<IFingerprinter>(new StubFingerprinter(stubResult)));
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(SchemaA));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body =
            await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.Equal("stub-token", body!.Representation);
    }

    [Fact]
    public async Task Compare_NonEmptySchemas_ReturnsOkWithScoreInRange()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        CompareSchemasResponse? body =
            await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.NotNull(body);
        Assert.InRange(body!.Score, SimilarityResult.MinimumScore, SimilarityResult.MaximumScore);
    }

    [Theory]
    [InlineData("", """{"type":"object"}""")]
    [InlineData("   ", """{"type":"object"}""")]
    [InlineData("""{"type":"object"}""", "")]
    public async Task Compare_BlankSchema_ReturnsBadRequestProblemDetails(string left, string right)
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(left, right));

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Compare_MissingField_ReturnsBadRequest()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new { leftSchema = SchemaA });

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Compare_MalformedRequestJson_ReturnsBadRequestProblemDetails()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        using var content = new StringContent("{ not valid json", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync(CompareRoute, content);

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Compare_UsesRegisteredServices()
    {
        // Both contracts are resolved through dependency injection, and the
        // orchestration fingerprints each schema before comparing.
        var stubFingerprint = FingerprintResult.Success(new StubFingerprint("token"));
        using WebApplicationFactory<Program> factory = CreateFactory(services =>
        {
            services.AddSingleton<IFingerprinter>(new StubFingerprinter(stubFingerprint));
            services.AddSingleton<ISimilarityComparer>(
                new StubSimilarityComparer(SimilarityResult.Success(42m)));
        });
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareSchemasResponse? body =
            await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.Equal(42m, body!.Score);
    }

    [Fact]
    public async Task Compare_IncomparableFingerprints_ReturnsUnprocessableEntity()
    {
        // A comparison failure from the Core contract maps to 422, independently
        // of the fake implementation.
        using WebApplicationFactory<Program> factory = CreateFactory(services =>
            services.AddSingleton<ISimilarityComparer>(
                new StubSimilarityComparer(
                    SimilarityResult.Failure(SimilarityError.IncompatibleFingerprints))));
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB));

        await AssertIsProblemAsync(response, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Compare_FingerprintFailure_ReturnsBadRequest()
    {
        // A fingerprinting failure from the Core contract maps to 400 even though
        // the HTTP request itself is well-formed.
        using WebApplicationFactory<Program> factory = CreateFactory(services =>
            services.AddSingleton<IFingerprinter>(
                new StubFingerprinter(FingerprintResult.Failure(SchemaInputError.EmptyInput))));
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(SchemaA, SchemaB));

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UnknownRoute_ReturnsNotFoundProblemDetails()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/api/similarity/does-not-exist");

        await AssertIsProblemAsync(response, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Fingerprint_NullRequestBody_ReturnsBadRequestProblemDetails()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        using var content = new StringContent("null", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync(FingerprintRoute, content);

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Compare_NullRequestBody_ReturnsBadRequestProblemDetails()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        using var content = new StringContent("null", Encoding.UTF8, "application/json");
        HttpResponseMessage response = await client.PostAsync(CompareRoute, content);

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Fingerprint_GetOnPostOnlyRoute_ReturnsMethodNotAllowedProblemDetails()
    {
        using WebApplicationFactory<Program> factory = new();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(FingerprintRoute);

        await AssertIsProblemAsync(response, HttpStatusCode.MethodNotAllowed);
    }

    private static WebApplicationFactory<Program> CreateFactory(Action<IServiceCollection> configure) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(configure));

    private static async Task AssertIsProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatusCode)
    {
        Assert.Equal(expectedStatusCode, response.StatusCode);
        Assert.Equal(ProblemJsonMediaType, response.Content.Headers.ContentType?.MediaType);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal((int)expectedStatusCode, problem!.Status);
    }
}
