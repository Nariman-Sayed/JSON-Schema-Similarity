using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace JsonSchemaSimilarity.Cli;

/// <summary>One explicit reference edge of the node serialization format 1.0.</summary>
/// <param name="From">Source node id.</param>
/// <param name="Relation">JSON Pointer of the reference inside the source node.</param>
/// <param name="To">Target node id, or the original reference URI when it does not map to a local node.</param>
/// <param name="Required">Draft 3 property required flag when the edge sits on a property.</param>
public sealed record SerializedEdge(string From, string Relation, string To, bool? Required);

/// <summary>One schema split into node strings, following format version 1.0.</summary>
public sealed record SerializedSchema(
    string File,
    string FormatVersion,
    string Root,
    IReadOnlyDictionary<string, string> Nodes,
    IReadOnlyList<SerializedEdge> Edges)
{
    public const string CurrentFormatVersion = "1.0";

    public const string ReferenceMarker = "<edge>";
}

/// <summary>
/// C# port of docs/research/blaze-canonicalization/serialize_nodes.py, format
/// version 1.0. The input is a Blaze canonicalized schema. The output is one
/// compact JSON string per node plus explicit reference edges.
/// </summary>
/// <remarks>
/// Node object keys are sorted by Unicode code point, matching Python's
/// <c>json.dumps(sort_keys=True)</c>. Number tokens keep the text from the
/// canonical input instead of being re-formatted, because the canonical input
/// is already deterministic. String escaping uses
/// <see cref="JavaScriptEncoder.UnsafeRelaxedJsonEscaping"/>, which leaves
/// non-ASCII characters unescaped like Python's <c>ensure_ascii=False</c>.
/// </remarks>
public static class CanonicalNodeSerializer
{
    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Indented = false,
    };

    /// <summary>Splits canonical schema text into format 1.0 nodes and edges.</summary>
    /// <param name="canonicalJson">Blaze canonicalized schema text.</param>
    /// <param name="file">Value copied into the <c>file</c> member.</param>
    public static SerializedSchema Serialize(string canonicalJson, string file)
    {
        ArgumentNullException.ThrowIfNull(canonicalJson);
        ArgumentNullException.ThrowIfNull(file);

        JsonNode? parsed = JsonNode.Parse(canonicalJson);
        if (parsed is not JsonObject root)
        {
            throw new FormatException("The canonical schema must be a JSON object.");
        }

        string schemaUri = root["$schema"] is JsonValue schemaValue &&
            schemaValue.TryGetValue(out string? uri)
            ? uri ?? string.Empty
            : string.Empty;
        bool isDraft3 = schemaUri.Contains("draft-03", StringComparison.Ordinal);

        var sourceNodes = new SortedDictionary<string, JsonNode?>(StringComparer.Ordinal);
        var referenceMap = new Dictionary<string, string>(StringComparer.Ordinal);
        string rootId;

        JsonObject? definitions = root["definitions"] as JsonObject;
        bool numberedGraph = definitions is { Count: > 0 } &&
            definitions.All(pair => IsDigits(pair.Key));

        if (numberedGraph)
        {
            foreach ((string nodeId, JsonNode? node) in definitions!)
            {
                sourceNodes[nodeId] = node?.DeepClone();
                referenceMap[$"#/definitions/{nodeId}"] = nodeId;
            }

            rootId = sourceNodes.ContainsKey("0")
                ? "0"
                : sourceNodes.Keys.OrderBy(key => int.Parse(key, System.Globalization.CultureInfo.InvariantCulture)).First();

            JsonArray? rootRefs = root["extends"] as JsonArray ?? root["allOf"] as JsonArray;
            if (rootRefs is { Count: > 0 } &&
                rootRefs[0] is JsonObject firstRef &&
                firstRef["$ref"] is JsonValue targetValue &&
                targetValue.TryGetValue(out string? target) &&
                target is not null &&
                referenceMap.TryGetValue(target, out string? mapped))
            {
                rootId = mapped;
            }
        }
        else
        {
            var rootCopy = (JsonObject)root.DeepClone();
            rootCopy.Remove("$defs");
            rootCopy.Remove("definitions");
            sourceNodes["0"] = rootCopy;
            rootId = "0";

            foreach (string keyword in new[] { "$defs", "definitions" })
            {
                if (root[keyword] is not JsonObject named)
                {
                    continue;
                }

                foreach ((string name, JsonNode? node) in named)
                {
                    string nodeId = $"{keyword}/{name}";
                    sourceNodes[nodeId] = node?.DeepClone();
                    referenceMap[$"#/{keyword}/{EscapePointerPart(name)}"] = nodeId;
                }
            }
        }

        var nodes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var edges = new List<SerializedEdge>();
        foreach ((string nodeId, JsonNode? node) in sourceNodes)
        {
            JsonNode? transformed = Walk(node, "$", null, null, nodeId, isDraft3, referenceMap, edges);
            nodes[nodeId] = WriteCompact(transformed);
        }

        edges.Sort(static (left, right) =>
        {
            int byFrom = string.CompareOrdinal(left.From, right.From);
            if (byFrom != 0)
            {
                return byFrom;
            }

            int byRelation = string.CompareOrdinal(left.Relation, right.Relation);
            return byRelation != 0 ? byRelation : string.CompareOrdinal(left.To, right.To);
        });

        return new SerializedSchema(file, SerializedSchema.CurrentFormatVersion, rootId, nodes, edges);
    }

    private static JsonNode? Walk(
        JsonNode? value,
        string path,
        string? propertyPath,
        bool? propertyRequired,
        string nodeId,
        bool isDraft3,
        IReadOnlyDictionary<string, string> referenceMap,
        List<SerializedEdge> edges)
    {
        if (value is JsonObject source)
        {
            string? target = source["$ref"] is JsonValue refValue &&
                refValue.TryGetValue(out string? refText)
                ? refText
                : null;

            if (target is not null)
            {
                bool onProperty = propertyPath is not null &&
                    (string.Equals(path, propertyPath, StringComparison.Ordinal) ||
                     path.StartsWith(propertyPath + "/extends/", StringComparison.Ordinal));

                edges.Add(new SerializedEdge(
                    nodeId,
                    path,
                    referenceMap.TryGetValue(target, out string? mapped) ? mapped : target,
                    onProperty ? propertyRequired : null));
            }

            var result = new JsonObject();
            foreach ((string key, JsonNode? child) in source)
            {
                if (key == "$ref" && target is not null)
                {
                    result[key] = SerializedSchema.ReferenceMarker;
                    continue;
                }

                string childPath = $"{path}/{EscapePointerPart(key)}";
                if (key == "properties" && child is JsonObject properties)
                {
                    var rewritten = new JsonObject();
                    foreach ((string name, JsonNode? propertySchema) in properties)
                    {
                        string propertyJsonPath = $"{childPath}/{EscapePointerPart(name)}";
                        bool? required = null;
                        if (propertySchema is JsonObject propertyObject &&
                            propertyObject["required"] is JsonValue requiredValue &&
                            requiredValue.TryGetValue(out bool explicitRequired))
                        {
                            required = explicitRequired;
                        }
                        else if (isDraft3)
                        {
                            required = false;
                        }

                        rewritten[name] = Walk(
                            propertySchema,
                            propertyJsonPath,
                            propertyJsonPath,
                            required,
                            nodeId,
                            isDraft3,
                            referenceMap,
                            edges);
                    }

                    result[key] = rewritten;
                }
                else
                {
                    result[key] = Walk(
                        child,
                        childPath,
                        propertyPath,
                        propertyRequired,
                        nodeId,
                        isDraft3,
                        referenceMap,
                        edges);
                }
            }

            return result;
        }

        if (value is JsonArray array)
        {
            var result = new JsonArray();
            for (int index = 0; index < array.Count; index++)
            {
                result.Add(Walk(
                    array[index],
                    $"{path}/{index}",
                    propertyPath,
                    propertyRequired,
                    nodeId,
                    isDraft3,
                    referenceMap,
                    edges));
            }

            return result;
        }

        return value?.DeepClone();
    }

    private static string WriteCompact(JsonNode? node)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, WriterOptions))
        {
            WriteNode(writer, node);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static void WriteNode(Utf8JsonWriter writer, JsonNode? node)
    {
        switch (node)
        {
            case null:
                writer.WriteNullValue();
                return;

            case JsonObject obj:
            {
                writer.WriteStartObject();
                var names = new List<string>(obj.Select(pair => pair.Key));
                names.Sort(CompareCodePoints);
                foreach (string name in names)
                {
                    writer.WritePropertyName(name);
                    WriteNode(writer, obj[name]);
                }

                writer.WriteEndObject();
                return;
            }

            case JsonArray array:
                writer.WriteStartArray();
                foreach (JsonNode? item in array)
                {
                    WriteNode(writer, item);
                }

                writer.WriteEndArray();
                return;

            case JsonValue scalar:
            {
                JsonValueKind kind = scalar.GetValueKind();
                switch (kind)
                {
                    case JsonValueKind.String:
                        writer.WriteStringValue(scalar.GetValue<string>());
                        return;
                    case JsonValueKind.True:
                        writer.WriteBooleanValue(true);
                        return;
                    case JsonValueKind.False:
                        writer.WriteBooleanValue(false);
                        return;
                    case JsonValueKind.Null:
                        writer.WriteNullValue();
                        return;
                    default:
                        if (scalar.TryGetValue(out JsonElement element))
                        {
                            writer.WriteRawValue(element.GetRawText(), skipInputValidation: true);
                        }
                        else
                        {
                            writer.WriteRawValue(scalar.ToJsonString(), skipInputValidation: true);
                        }

                        return;
                }
            }

            default:
                writer.WriteRawValue(node.ToJsonString(), skipInputValidation: true);
                return;
        }
    }

    private static bool IsDigits(string value) =>
        value.Length > 0 && value.All(char.IsDigit);

    private static string EscapePointerPart(string value) =>
        value.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private static int CompareCodePoints(string left, string right)
    {
        int leftIndex = 0;
        int rightIndex = 0;
        while (leftIndex < left.Length && rightIndex < right.Length)
        {
            int leftPoint = CodePointAt(left, ref leftIndex);
            int rightPoint = CodePointAt(right, ref rightIndex);
            if (leftPoint != rightPoint)
            {
                return leftPoint < rightPoint ? -1 : 1;
            }
        }

        return (left.Length - leftIndex).CompareTo(right.Length - rightIndex);
    }

    private static int CodePointAt(string text, ref int index)
    {
        char current = text[index];
        if (char.IsHighSurrogate(current) &&
            index + 1 < text.Length &&
            char.IsLowSurrogate(text[index + 1]))
        {
            int point = char.ConvertToUtf32(current, text[index + 1]);
            index += 2;
            return point;
        }

        index++;
        return current;
    }
}
