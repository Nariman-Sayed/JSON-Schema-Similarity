using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JsonSchemaSimilarity.Api.Tests;

public class FindSimilarUiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public FindSimilarUiTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_FindPage_ReturnsHtmlWithMainElementIds()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/find/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        string html = await response.Content.ReadAsStringAsync();
        foreach (string id in new[]
                 {
                     "schema-files",
                     "load-samples",
                     "run-compare",
                     "progress-text",
                     "results-body",
                     "file-count",
                     "error-output"
                 })
        {
            Assert.Contains($"id=\"{id}\"", html);
        }
    }

    [Fact]
    public async Task Get_FindScript_ReturnsJavaScript()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/find/find.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("javascript", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Get_SampleSchemaFiles_AreServed()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/samples/person-a.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"name\"", body);
    }
}
