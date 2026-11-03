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

public class RequestMetricsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string SchemaA = """{"type":"object"}""";
    private const string SchemaB = """{"type":"array"}""";

    // Multi-byte characters ("é", "漢", "字") ensure the size assertions
    // distinguish UTF-8 bytes from character count.
    private const string FingerprintRepresentation = "stub-é-漢字";
    private const string LeftRepresentation = "left-é";
    private const string RightRepresentation = "right-漢字";

    private const string FingerprintRoute = "/api/similarity/fingerprint";
    private const string CompareRoute = "/api/similarity/compare";

    private const string ProblemJsonMediaType = "application/problem+json";

    private const string FingerprintRequestWithoutMetrics =
        """{"schema":"{\"type\":\"object\"}"}""";

    private const string FingerprintRequestIncludeMetricsTrue =
        """{"schema":"{\"type\":\"object\"}","includeMetrics":true}""";

    private const string FingerprintRequestIncludeMetricsFalse =
        """{"schema":"{\"type\":\"object\"}","includeMetrics":false}""";

    private const string FingerprintRequestIncludeMetricsTrueUnknownAlgorithm =
        """{"schema":"{\"type\":\"object\"}","algorithm":"nope","includeMetrics":true}""";

    private const string FingerprintRequestIncludeMetricsTrueBlankSchema =
        """{"schema":"   ","includeMetrics":true}""";

    private const string CompareRequestWithoutMetrics =
        """{"leftSchema":"{\"type\":\"object\"}","rightSchema":"{\"type\":\"array\"}"}""";

    private const string CompareRequestIncludeMetricsTrue =
        """{"leftSchema":"{\"type\":\"object\"}","rightSchema":"{\"type\":\"array\"}","includeMetrics":true}""";

    private const string CompareRequestIncludeMetricsFalse =
        """{"leftSchema":"{\"type\":\"object\"}","rightSchema":"{\"type\":\"array\"}","includeMetrics":false}""";

    private const string CompareRequestIncludeMetricsTrueUnknownAlgorithm =
        """{"leftSchema":"{\"type\":\"object\"}","rightSchema":"{\"type\":\"array\"}","algorithm":"nope","includeMetrics":true}""";

    private const string CompareRequestIncludeMetricsTrueBlankSchema =
        """{"leftSchema":"","rightSchema":"{\"type\":\"array\"}","includeMetrics":true}""";

    private readonly WebApplicationFactory<Program> _factory;

    public RequestMetricsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData(FingerprintRoute, FingerprintRequestWithoutMetrics)]
    [InlineData(CompareRoute, CompareRequestWithoutMetrics)]
    public async Task WithoutIncludeMetrics_ResponseJsonHasNoMetricsProperty(string route, string requestJson)
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync(route, Json(requestJson));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string responseJson = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("\"metrics\"", responseJson, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(FingerprintRoute, FingerprintRequestWithoutMetrics, FingerprintRequestIncludeMetricsFalse)]
    [InlineData(CompareRoute, CompareRequestWithoutMetrics, CompareRequestIncludeMetricsFalse)]
    public async Task IncludeMetricsFalse_BehavesLikeOmitted(
        string route,
        string omittedRequestJson,
        string falseRequestJson)
    {
        using WebApplicationFactory<Program> factory = CreateMetricsFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage omittedResponse = await client.PostAsync(route, Json(omittedRequestJson));
        HttpResponseMessage falseResponse = await client.PostAsync(route, Json(falseRequestJson));

        Assert.Equal(HttpStatusCode.OK, omittedResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, falseResponse.StatusCode);

        string omittedJson = await omittedResponse.Content.ReadAsStringAsync();
        string falseJson = await falseResponse.Content.ReadAsStringAsync();

        Assert.Equal(omittedJson, falseJson);
        Assert.DoesNotContain("\"metrics\"", falseJson, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Fingerprint_IncludeMetricsTrue_ReturnsSizeInUtf8BytesAndTiming()
    {
        using WebApplicationFactory<Program> factory = CreateMetricsFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync(
            FingerprintRoute,
            Json(FingerprintRequestIncludeMetricsTrue));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body =
            await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();

        Assert.NotNull(body);
        Assert.Equal(FingerprintRepresentation, body!.Representation);
        Assert.NotNull(body.Metrics);

        int expectedBytes = Encoding.UTF8.GetByteCount(FingerprintRepresentation);
        Assert.Equal(expectedBytes, body.Metrics!.RepresentationSizeBytes);
        Assert.True(expectedBytes > FingerprintRepresentation.Length);
        Assert.True(body.Metrics.FingerprintMilliseconds >= 0);
    }

    [Fact]
    public async Task Compare_IncludeMetricsTrue_ReturnsBothSizesAndTimings()
    {
        var fingerprinter = new SchemaTextFingerprinter(
            SchemaA,
            LeftRepresentation,
            SchemaB,
            RightRepresentation);
        using WebApplicationFactory<Program> factory = CreateMetricsFactory(fingerprinter);
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync(
            CompareRoute,
            Json(CompareRequestIncludeMetricsTrue));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        CompareSchemasResponse? body =
            await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();

        Assert.NotNull(body);
        Assert.NotNull(body!.Metrics);

        int expectedLeftBytes = Encoding.UTF8.GetByteCount(LeftRepresentation);
        int expectedRightBytes = Encoding.UTF8.GetByteCount(RightRepresentation);
        Assert.Equal(expectedLeftBytes, body.Metrics!.LeftRepresentationSizeBytes);
        Assert.Equal(expectedRightBytes, body.Metrics.RightRepresentationSizeBytes);
        Assert.True(expectedLeftBytes > LeftRepresentation.Length);
        Assert.True(expectedRightBytes > RightRepresentation.Length);
        Assert.True(body.Metrics.FingerprintMilliseconds >= 0);
        Assert.True(body.Metrics.CompareMilliseconds >= 0);
    }

    [Theory]
    [InlineData(FingerprintRoute, FingerprintRequestIncludeMetricsTrueUnknownAlgorithm)]
    [InlineData(CompareRoute, CompareRequestIncludeMetricsTrueUnknownAlgorithm)]
    public async Task UnknownAlgorithm_WithIncludeMetrics_ReturnsBadRequestWithoutMetrics(
        string route,
        string requestJson)
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync(route, Json(requestJson));

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.DoesNotContain(
            "\"metrics\"",
            await response.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(FingerprintRoute, FingerprintRequestIncludeMetricsTrueBlankSchema)]
    [InlineData(CompareRoute, CompareRequestIncludeMetricsTrueBlankSchema)]
    public async Task InvalidSchema_WithIncludeMetrics_ReturnsBadRequestWithoutMetrics(
        string route,
        string requestJson)
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync(route, Json(requestJson));

        await AssertIsProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.DoesNotContain(
            "\"metrics\"",
            await response.Content.ReadAsStringAsync(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RawRequest_UsesCamelCaseIncludeMetricsField()
    {
        using WebApplicationFactory<Program> factory = CreateMetricsFactory();
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.PostAsync(
            FingerprintRoute,
            Json("""{"schema":"{\"type\":\"object\"}","includeMetrics":true}"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string responseJson = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"metrics\"", responseJson, StringComparison.OrdinalIgnoreCase);
    }

    private static WebApplicationFactory<Program> CreateMetricsFactory(
        IFingerprinter? fingerprinter = null,
        ISimilarityComparer? comparer = null) =>
        new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.AddSingleton(fingerprinter ?? new StubFingerprinter(
                    FingerprintResult.Success(new StubFingerprint(FingerprintRepresentation))));
                services.AddSingleton(comparer ?? new StubSimilarityComparer(
                    SimilarityResult.Success(42m)));
            }));

    private static StringContent Json(string json) =>
        new(json, Encoding.UTF8, "application/json");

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

    /// <summary>
    /// A test-only fingerprinter that maps each of two known schema texts to a
    /// distinct representation, so comparison metrics can be checked per side.
    /// </summary>
    private sealed class SchemaTextFingerprinter(
        string firstSchema,
        string firstRepresentation,
        string secondSchema,
        string secondRepresentation) : IFingerprinter
    {
        public FingerprintResult Fingerprint(JsonSchemaDocument schema)
        {
            string representation = schema.RawJson == firstSchema
                ? firstRepresentation
                : schema.RawJson == secondSchema
                    ? secondRepresentation
                    : throw new InvalidOperationException($"Unexpected schema: {schema.RawJson}");

            return FingerprintResult.Success(new StubFingerprint(representation));
        }
    }
}
