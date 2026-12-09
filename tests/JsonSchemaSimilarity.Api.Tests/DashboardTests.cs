using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace JsonSchemaSimilarity.Api.Tests;

public class DashboardTests : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] MainElementIds =
    {
        "report-file",
        "report-select",
        "report-note",
        "report-overview",
        "run-metadata",
        "failures-list",
        "pairs-section",
        "pairs-table",
        "pairs-body",
        "min-score",
        "id-filter",
        "pair-view",
        "pair-title",
        "left-pane",
        "right-pane",
        "reviewer-name",
        "decision-same",
        "decision-near-duplicate",
        "decision-different",
        "decision-unsure",
        "decision-note",
        "decided-count",
        "export-decisions",
        "import-decisions",
        "error-output"
    };

    private readonly WebApplicationFactory<Program> _factory;

    public DashboardTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_Dashboard_ReturnsHtmlWithMainElementIds()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/dashboard/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);

        string html = await response.Content.ReadAsStringAsync();
        foreach (string id in MainElementIds)
        {
            Assert.Contains($"id=\"{id}\"", html);
        }

        Assert.Contains("id=\"min-score\" min=\"0\" max=\"100\"", html);
    }

    [Fact]
    public async Task Get_DashboardScript_ReturnsJavaScriptWithoutInnerHTML()
    {
        HttpClient client = _factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/dashboard/dashboard.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("javascript", response.Content.Headers.ContentType?.MediaType);

        string script = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("innerHTML", script);
    }

    [Fact]
    public void SyntheticReportFixture_ParsesAsFormatVersion1()
    {
        string path = FindFixtureFile(Path.Combine("Fixtures", "synthetic-report.json"));

        string json = File.ReadAllText(path);
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        Assert.Equal(JsonValueKind.Object, root.ValueKind);
        Assert.True(root.TryGetProperty("formatVersion", out JsonElement formatVersion));
        Assert.Equal(JsonValueKind.Number, formatVersion.ValueKind);
        Assert.Equal(1, formatVersion.GetInt32());

        Assert.True(root.TryGetProperty("note", out JsonElement note));
        Assert.Contains("made up", note.GetString());

        Assert.True(root.TryGetProperty("pairs", out JsonElement pairs));
        Assert.Equal(JsonValueKind.Array, pairs.ValueKind);
        Assert.NotEmpty(pairs.EnumerateArray());

        // The pipeline writes percentages from 0 to 100, not fractions.
        Assert.True(root.TryGetProperty("run", out JsonElement run));
        Assert.Equal(80, run.GetProperty("threshold").GetInt32());
        foreach (JsonElement pair in pairs.EnumerateArray())
        {
            double score = pair.GetProperty("score").GetDouble();
            Assert.InRange(score, 0.0, 100.0);
        }
    }

    private static string FindFixtureFile(string relativePath)
    {
        // The fixture lives in the test project source tree. Walking up from the
        // test output directory finds it without a csproj copy step.
        DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
        for (int depth = 0; depth < 10 && directory is not null; depth++)
        {
            string candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"The fixture {relativePath} was not found between {AppContext.BaseDirectory} and its parent directories.");
    }
}
