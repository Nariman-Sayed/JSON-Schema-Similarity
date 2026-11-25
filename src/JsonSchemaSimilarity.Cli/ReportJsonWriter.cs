using System.Text;
using System.Text.Json;

namespace JsonSchemaSimilarity.Cli;

// Writes the report as UTF-8 without a byte order mark, indented, with LF
// line endings. System.Text.Json formats numbers with the invariant culture
// and the report contains no timestamps, so the same input and options give
// byte-identical output on every run.
public static class ReportJsonWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static string Write(PipelineReport report) => JsonSerializer.Serialize(report, SerializerOptions);

    public static void WriteToFile(PipelineReport report, string outputPath)
    {
        string fullOutputPath = Path.GetFullPath(outputPath);
        string? directory = Path.GetDirectoryName(fullOutputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fullOutputPath, Write(report), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
