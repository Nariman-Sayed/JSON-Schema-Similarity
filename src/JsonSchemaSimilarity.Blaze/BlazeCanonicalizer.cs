using System.Text.Json;

namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// The default canonicalizer. It checks that the schema text is a JSON object,
/// detects the declared draft from the $schema member, and then runs the
/// canonicalize executable through an <see cref="IProcessRunner"/>.
/// </summary>
public sealed class BlazeCanonicalizer : IBlazeCanonicalizer
{
    private readonly IProcessRunner _processRunner;
    private readonly BlazeCanonicalizerOptions _options;

    public BlazeCanonicalizer(IProcessRunner processRunner, BlazeCanonicalizerOptions? options = null)
    {
        _processRunner = processRunner ?? throw new ArgumentNullException(nameof(processRunner));
        _options = options ?? new BlazeCanonicalizerOptions();
    }

    public BlazeCanonicalizationResult Canonicalize(string schemaJson)
    {
        if (schemaJson is null)
        {
            throw new ArgumentNullException(nameof(schemaJson));
        }

        ValidateOptions();
        string detectedSchema = DetectSupportedDraft(schemaJson);

        ProcessRunResult run = _processRunner.Run(schemaJson, _options);
        if (run.ExitCode != 0)
        {
            throw new BlazeFailedException(run.ExitCode, run.StandardError);
        }

        return new BlazeCanonicalizationResult(run.StandardOutput.TrimEnd(), detectedSchema, _options.BlazeCommit);
    }

    private void ValidateOptions()
    {
        if (string.IsNullOrWhiteSpace(_options.ExecutablePath))
        {
            throw new BlazeNotFoundException();
        }

        if (_options.Timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(BlazeCanonicalizerOptions.Timeout),
                _options.Timeout,
                "The timeout must be greater than zero.");
        }
    }

    private string DetectSupportedDraft(string schemaJson)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(schemaJson);
        }
        catch (JsonException exception)
        {
            throw new InvalidSchemaException($"The schema text is not valid JSON: {exception.Message}", exception);
        }

        using (document)
        {
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidSchemaException(
                    $"The schema text is valid JSON but the root is a {root.ValueKind} value, not a JSON object.");
            }

            if (!root.TryGetProperty("$schema", out JsonElement schemaMember)
                || schemaMember.ValueKind != JsonValueKind.String
                || schemaMember.GetString() is not { } detected)
            {
                throw new UnsupportedDraftException(null, _options.SupportedDrafts);
            }

            string normalized = NormalizeDraftUri(detected);
            bool supported = _options.SupportedDrafts.Any(draft =>
                string.Equals(NormalizeDraftUri(draft), normalized, StringComparison.OrdinalIgnoreCase));

            if (!supported)
            {
                throw new UnsupportedDraftException(detected, _options.SupportedDrafts);
            }

            return detected;
        }
    }

    /// <summary>
    /// Normalizes a $schema value for comparison: surrounding whitespace is
    /// removed, a trailing "#" is removed, and https is treated as http.
    /// </summary>
    internal static string NormalizeDraftUri(string value)
    {
        string trimmed = value.Trim();
        if (trimmed.EndsWith('#'))
        {
            trimmed = trimmed[..^1];
        }

        if (trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = string.Concat("http://", trimmed.AsSpan(8));
        }

        return trimmed;
    }
}
