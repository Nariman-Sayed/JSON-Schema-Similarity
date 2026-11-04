using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JsonSchemaSimilarity.Api.Tests;

public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string HealthRoute = "/health";
    private const string UnknownRoute = "/api/similarity/does-not-exist";

    private const string ProblemJsonMediaType = "application/problem+json";

    private readonly WebApplicationFactory<Program> _factory;

    public HealthEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_Get_ReturnsOkWithHealthyBody()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(HealthRoute);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_Post_ReturnsMethodNotAllowedProblemDetails()
    {
        HttpClient client = _factory.CreateClient();

        using var content = new StringContent(string.Empty);
        HttpResponseMessage response = await client.PostAsync(HealthRoute, content);

        await AssertIsProblemAsync(response, HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task UnknownRoute_ReturnsNotFoundProblemDetails()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(UnknownRoute);

        await AssertIsProblemAsync(response, HttpStatusCode.NotFound);
    }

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
