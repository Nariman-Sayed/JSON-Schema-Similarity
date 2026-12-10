using System.Text.Json.Nodes;

namespace JsonSchemaSimilarity.Cli.Tests;

/// <summary>
/// Checks the C# node serializer against the output of the Python reference at
/// docs/research/blaze-canonicalization/serialize_nodes.py, using the stored
/// serialization-results.json for the 28 sample schemas.
/// </summary>
public class CanonicalNodeSerializerTests
{
    private static string TestData(string relative) =>
        Path.Combine(AppContext.BaseDirectory, "TestData", relative);

    [Fact]
    public void Serialize_MatchesEveryStoredPythonResult()
    {
        JsonArray expected = JsonNode.Parse(File.ReadAllText(TestData("serialization-results.json")))!.AsArray();
        Assert.Equal(28, expected.Count);

        foreach (JsonNode? entry in expected)
        {
            string file = entry!["file"]!.GetValue<string>();
            string canonicalPath = TestData(file.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(canonicalPath), $"Missing canonical fixture: {canonicalPath}");

            SerializedSchema actual = CanonicalNodeSerializer.Serialize(File.ReadAllText(canonicalPath), file);

            Assert.Equal(entry["format_version"]!.GetValue<string>(), actual.FormatVersion);
            Assert.Equal(entry["root"]!.GetValue<string>(), actual.Root);

            JsonObject expectedNodes = entry["nodes"]!.AsObject();
            Assert.Equal(expectedNodes.Count, actual.Nodes.Count);
            foreach ((string nodeId, JsonNode? expectedText) in expectedNodes)
            {
                Assert.True(actual.Nodes.ContainsKey(nodeId), $"{file}: missing node {nodeId}");
                Assert.Equal(expectedText!.GetValue<string>(), actual.Nodes[nodeId]);
            }

            JsonArray expectedEdges = entry["edges"]!.AsArray();
            Assert.Equal(expectedEdges.Count, actual.Edges.Count);
            for (int index = 0; index < expectedEdges.Count; index++)
            {
                JsonObject expectedEdge = expectedEdges[index]!.AsObject();
                SerializedEdge edge = actual.Edges[index];
                Assert.Equal(expectedEdge["from"]!.GetValue<string>(), edge.From);
                Assert.Equal(expectedEdge["relation"]!.GetValue<string>(), edge.Relation);
                Assert.Equal(expectedEdge["to"]!.GetValue<string>(), edge.To);

                JsonNode? required = expectedEdge["required"];
                Assert.Equal(required is null ? (bool?)null : required.GetValue<bool>(), edge.Required);
            }
        }
    }

    [Fact]
    public void Serialize_NodeTextIsCompactAndKeysAreSorted()
    {
        string canonical = File.ReadAllText(TestData(Path.Combine("schemas", "01-basic.canonical.json")));

        SerializedSchema serialized = CanonicalNodeSerializer.Serialize(canonical, "01-basic.canonical.json");

        foreach (string text in serialized.Nodes.Values)
        {
            Assert.DoesNotContain(": ", text, StringComparison.Ordinal);
            Assert.DoesNotContain(", ", text, StringComparison.Ordinal);
        }

        string root = serialized.Nodes[serialized.Root];
        Assert.StartsWith("{\"additionalProperties\"", root, StringComparison.Ordinal);
    }

    [Fact]
    public void Serialize_NonObjectRoot_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => CanonicalNodeSerializer.Serialize("[]", "array.json"));
    }
}
