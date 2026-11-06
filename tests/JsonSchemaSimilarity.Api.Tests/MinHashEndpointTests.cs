using System.Net;
using System.Net.Http.Json;
using JsonSchemaSimilarity.Api.Contracts;
using JsonSchemaSimilarity.Core.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JsonSchemaSimilarity.Api.Tests;

public class MinHashEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string FingerprintRoute = "/api/similarity/fingerprint";
    private const string CompareRoute = "/api/similarity/compare";

    private const string PersonA = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "type": "object",
          "properties": {
            "name": { "type": "string" },
            "age": { "type": "integer" }
          },
          "required": ["name"]
        }
        """;

    private const string PersonPropertyOrder = """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "type": "object",
          "properties": {
            "age": { "type": "integer" },
            "name": { "type": "string" }
          },
          "required": ["name"]
        }
        """;

    private readonly WebApplicationFactory<Program> _factory;

    public MinHashEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Fingerprint_MinHashAlgorithm_ReturnsOkWithNonEmptyRepresentation()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(PersonA, "minhash"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        FingerprintSchemaResponse? body =
            await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.Representation));
    }

    [Fact]
    public async Task Fingerprint_SameSchemaTwice_ReturnsSameRepresentation()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage firstResponse = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(PersonA, "minhash"));
        HttpResponseMessage secondResponse = await client.PostAsJsonAsync(
            FingerprintRoute,
            new FingerprintSchemaRequest(PersonA, "minhash"));

        FingerprintSchemaResponse? first =
            await firstResponse.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        FingerprintSchemaResponse? second =
            await secondResponse.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first!.Representation, second!.Representation);
    }

    [Fact]
    public async Task Compare_SamePropertiesInDifferentOrder_ReturnsMaximumScore()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(PersonA, PersonPropertyOrder, "minhash"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        CompareSchemasResponse? body =
            await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.NotNull(body);
        Assert.Equal(SimilarityResult.MaximumScore, body!.Score);
    }

    [Fact]
    public async Task Compare_MinHashAlgorithm_ReturnsScoreWithinDocumentedRange()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            CompareRoute,
            new CompareSchemasRequest(PersonA, PersonPropertyOrder, "minhash"));

        CompareSchemasResponse? body =
            await response.Content.ReadFromJsonAsync<CompareSchemasResponse>();
        Assert.NotNull(body);
        Assert.InRange(
            body!.Score,
            SimilarityResult.MinimumScore,
            SimilarityResult.MaximumScore);
    }
}
