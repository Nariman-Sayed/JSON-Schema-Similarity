using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Core.Algorithms;

public sealed record MinHashFingerprint(int[] HashValues) : Fingerprint
{
    // Fix 1: Type must be 'string' to match Fingerprint.Representation
    public override string Representation => string.Join(",", HashValues);
}

public sealed class MinHashFingerprinter : IFingerprinter
{
    private const int Prime = 2147483647; // 2^31 - 1
    private readonly int _numPermutations;
    private readonly int[] _a;
    private readonly int[] _b;

    public MinHashFingerprinter(int numPermutations = 128)
    {
        _numPermutations = numPermutations;
        _a = new int[numPermutations];
        _b = new int[numPermutations];

        for (int i = 0; i < numPermutations; i++)
        {
            _a[i] = (int)(((i + 1) * 10007L + 3) % Prime);
            _b[i] = (int)(((i + 1) * 20011L + 7) % Prime);
        }
    }

    public FingerprintResult Fingerprint(JsonSchemaDocument document)
    {
        try
        {
            string jsonText = document.RawJson;
            using var doc = JsonDocument.Parse(jsonText);
            var tokens = ExtractTokens(doc.RootElement);

            if (tokens.Count == 0)
            {
                tokens.Add("empty_schema");
            }

            var tokenHashes = tokens.Select(HashToken).ToArray();
            var signature = new int[_numPermutations];

            for (int i = 0; i < _numPermutations; i++)
            {
                int minVal = int.MaxValue;
                long a = _a[i];
                long b = _b[i];

                foreach (var x in tokenHashes)
                {
                    int val = (int)((a * x + b) % Prime);
                    if (val < minVal) minVal = val;
                }
                signature[i] = minVal;
            }

            return FingerprintResult.Success(new MinHashFingerprint(signature));
        }
        catch (JsonException)
        {
            return FingerprintResult.Failure(new SchemaInputError());
        }
        catch (Exception)
        {
            return FingerprintResult.Failure(new SchemaInputError());
        }
    }

    private static int HashToken(string token)
    {
        using var md5 = MD5.Create();
        var bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(token));
        return Math.Abs(BitConverter.ToInt32(bytes, 0));
    }

    private static HashSet<string> ExtractTokens(JsonElement element)
    {
        var tokens = new HashSet<string>();

        void Walk(JsonElement el)
        {
            if (el.ValueKind != JsonValueKind.Object) return;

            if (el.TryGetProperty("type", out var typeProp))
                tokens.Add($"type:{typeProp}");

            if (el.TryGetProperty("properties", out var props) && props.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in props.EnumerateObject())
                {
                    var words = Regex.Replace(prop.Name, "([A-Z])", " $1").Replace("_", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var w in words)
                        tokens.Add($"prop_token:{w.ToLowerInvariant()}");

                    tokens.Add($"prop_name:{prop.Name}");
                    Walk(prop.Value);
                }
            }

            if (el.TryGetProperty("required", out var req) && req.ValueKind == JsonValueKind.Array)
            {
                foreach (var r in req.EnumerateArray())
                    tokens.Add($"required:{r.GetString()}");
            }

            foreach (var constraint in new[] { "minimum", "maximum", "minLength", "maxLength", "pattern" })
            {
                if (el.TryGetProperty(constraint, out _))
                    tokens.Add($"has_constraint:{constraint}");
            }

            if (el.TryGetProperty("$ref", out var refProp))
                tokens.Add($"ref:{refProp.GetString()}");
        }

        Walk(element);
        return tokens;
    }
}