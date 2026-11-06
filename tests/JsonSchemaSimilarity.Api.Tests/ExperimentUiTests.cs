using System.Net;
using System.Net.Http.Json;
using JsonSchemaSimilarity.Api.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JsonSchemaSimilarity.Api.Tests;

public class ExperimentUiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ExperimentUiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_Root_ReturnsHtmlWithElementIdsUsedByTheScript()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        string html = await response.Content.ReadAsStringAsync();
        foreach (string id in new[]
                 {
                     "algorithm-select",
                     "example-select",
                     "left-schema",
                     "right-schema",
                     "fingerprint-left",
                     "fingerprint-right",
                     "compare",
                     "include-metrics",
                     "fake-note",
                     "output",
                     "left-fingerprint",
                     "right-fingerprint",
                     "result-score",
                     "result-metrics",
                     "error-output"
                 })
        {
            Assert.Contains($"id=\"{id}\"", html);
        }
    }

    [Fact]
    public async Task Get_AppScript_ReturnsJavaScript()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/app.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("javascript", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_UnknownPage_StillReturnsProblemDetailsNotFound()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/no-such-page");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal((int)HttpStatusCode.NotFound, problem!.Status);
    }

    [Fact]
    public async Task FingerprintEndpoint_StillWorks()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/similarity/fingerprint",
            new FingerprintSchemaRequest("""{"type":"object"}"""));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        FingerprintSchemaResponse? body =
            await response.Content.ReadFromJsonAsync<FingerprintSchemaResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.Representation));
    }

    [Fact]
    public async Task HealthEndpoint_StillWorks()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
