using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Algorithms;

/// <summary>
/// Implements the <c>compact-bbit-minhash-v1</c> fingerprint from
/// docs/research/fingerprint-candidates/COMPACT_FINGERPRINT_SPEC.md.
/// </summary>
/// <remarks>
/// The fingerprint is always exactly 100 ASCII characters. The first 11
/// characters are an exact-equality prefix derived from the canonical JSON
/// bytes; the remaining 88 characters are an unpadded Base64URL encoding of 132
/// four-bit MinHash slots. Metadata keys are excluded from the structural
/// tokens but still affect the exact prefix.
/// </remarks>
public sealed class CompactFingerprinter : IFingerprinter
{
    private const int Seed = 42;
    private const int ExactBytes = 8;
    private const int BitsPerSlot = 4;
    private const int Mask = (1 << BitsPerSlot) - 1;

    private static readonly HashSet<string> SkipMetadataKeys = new(StringComparer.Ordinal)
    {
        "$schema",
        "$id",
        "id",
        "title",
        "description",
        "$comment",
        "examples",
        "default",
    };

    private static readonly HashSet<string> NumericConstraintKeys = new(StringComparer.Ordinal)
    {
        "minimum",
        "maximum",
        "exclusiveMinimum",
        "exclusiveMaximum",
        "minLength",
        "maxLength",
        "minItems",
        "maxItems",
        "minProperties",
        "maxProperties",
        "multipleOf",
        "divisibleBy",
    };

    /// <inheritdoc />
    public FingerprintResult Fingerprint(JsonSchemaDocument schema)
    {
        ArgumentNullException.ThrowIfNull(schema);

        if (string.IsNullOrWhiteSpace(schema.RawJson))
        {
            return FingerprintResult.Failure(SchemaInputError.EmptyInput);
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(schema.RawJson);
            JsonElement root = document.RootElement;

            byte[] canonicalBytes = CanonicalJson.ToUtf8Bytes(root);
            string exactPrefix = ComputeExactPrefix(canonicalBytes);

            HashSet<string> tokens = ExtractTokens(root);
            byte[] signature = ComputeSignature(tokens);

            return FingerprintResult.Success(new CompactFingerprint(exactPrefix, signature));
        }
        catch (JsonException)
        {
            // The Core contract has one input failure category. Invalid JSON is
            // reported the same way as empty input, as the existing MinHash
            // worked example does; see docs/contracts.md.
            return FingerprintResult.Failure(SchemaInputError.EmptyInput);
        }
        catch (Exception)
        {
            return FingerprintResult.Failure(SchemaInputError.EmptyInput);
        }
    }

    private static string ComputeExactPrefix(ReadOnlySpan<byte> canonicalBytes)
    {
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(canonicalBytes, digest);
        return Base64Url.Encode(digest[..ExactBytes]);
    }

    private static byte[] ComputeSignature(HashSet<string> tokens)
    {
        if (tokens.Count == 0)
        {
            tokens.Add("__empty__");
        }

        var packed = new byte[CompactFingerprint.SignatureBytes];
        for (int index = 0; index < CompactFingerprint.SlotCount; index++)
        {
            ulong minimum = ulong.MaxValue;
            foreach (string token in tokens)
            {
                ulong hash = Hash64(token, index);
                if (hash < minimum)
                {
                    minimum = hash;
                }
            }

            int slot = (int)(minimum & Mask);
            int byteIndex = index / 2;
            if ((index & 1) == 0)
            {
                packed[byteIndex] = (byte)((packed[byteIndex] & 0xF0) | slot);
            }
            else
            {
                packed[byteIndex] = (byte)((packed[byteIndex] & 0x0F) | (slot << 4));
            }
        }

        return packed;
    }

    private static ulong Hash64(string token, int slot)
    {
        string input = string.Create(
            CultureInfo.InvariantCulture,
            $"{Seed}:{slot}:{token}");

        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(Encoding.UTF8.GetBytes(input), digest);
        return BinaryPrimitives.ReadUInt64LittleEndian(digest);
    }

    private static HashSet<string> ExtractTokens(JsonElement root)
    {
        var tokens = new HashSet<string>(StringComparer.Ordinal);
        Walk(root, "$", tokens);
        return tokens;
    }

    private static void Walk(JsonElement element, string path, HashSet<string> tokens)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var members = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            foreach (JsonProperty property in element.EnumerateObject())
            {
                members[property.Name] = property.Value;
            }

            foreach ((string key, JsonElement value) in members)
            {
                if (SkipMetadataKeys.Contains(key))
                {
                    continue;
                }

                string keyPath = path + "." + key;

                if (key == "required" && value.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in value.EnumerateArray())
                    {
                        tokens.Add($"{path}.required:{CanonScalar(item)}");
                    }
                }
                else if ((key is "properties" or "definitions" or "$defs") &&
                         value.ValueKind == JsonValueKind.Object)
                {
                    foreach (JsonProperty property in value.EnumerateObject())
                    {
                        tokens.Add($"{keyPath}:{property.Name}");
                        Walk(property.Value, $"{keyPath}.{property.Name}", tokens);
                    }
                }
                else if ((key is "allOf" or "anyOf" or "oneOf") &&
                         value.ValueKind == JsonValueKind.Array)
                {
                    tokens.Add($"{keyPath}:count={value.GetArrayLength()}");
                    int index = 0;
                    foreach (JsonElement item in value.EnumerateArray())
                    {
                        Walk(item, $"{keyPath}[{index}]", tokens);
                        index++;
                    }
                }
                else if (key == "enum" && value.ValueKind == JsonValueKind.Array)
                {
                    tokens.Add($"{keyPath}:present");
                    foreach (JsonElement item in value.EnumerateArray())
                    {
                        tokens.Add($"{keyPath}={CanonScalar(item)}");
                    }
                }
                else if (NumericConstraintKeys.Contains(key) && value.ValueKind == JsonValueKind.Number)
                {
                    double number = double.Parse(value.GetRawText(), NumberStyles.Float, CultureInfo.InvariantCulture);
                    tokens.Add($"{keyPath}:present");
                    tokens.Add($"{keyPath}:sign={(number < 0 ? "neg" : "nonneg")}");
                    tokens.Add($"{keyPath}:scale={ScaleBucket(number)}");
                    tokens.Add($"{keyPath}={CanonScalar(value)}");
                }
                else if (value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                {
                    tokens.Add($"{keyPath}:present");
                    Walk(value, keyPath, tokens);
                }
                else
                {
                    tokens.Add($"{keyPath}:present");
                    tokens.Add($"{keyPath}={CanonScalar(value)}");
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            int index = 0;
            foreach (JsonElement item in element.EnumerateArray())
            {
                if (item.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                {
                    Walk(item, $"{path}[{index}]", tokens);
                }
                else
                {
                    tokens.Add($"{path}[]={CanonScalar(item)}");
                }

                index++;
            }
        }
    }

    private static string CanonScalar(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Null => "null",
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Number => CanonicalJson.FormatNumber(value),
            JsonValueKind.String => value.GetString()!,
            JsonValueKind.Object or JsonValueKind.Array => CanonicalJson.ToJsonString(value),
            _ => throw new JsonException($"Unsupported JSON value kind: {value.ValueKind}."),
        };
    }

    private static string ScaleBucket(double value)
    {
        double absolute = Math.Abs(value);
        if (absolute < 100)
        {
            return "small";
        }

        return absolute < 10_000 ? "medium" : "large";
    }
}
