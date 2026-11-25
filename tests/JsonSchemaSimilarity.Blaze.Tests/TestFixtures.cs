namespace JsonSchemaSimilarity.Blaze.Tests;

internal static class TestFixtures
{
    public static string Read(string fileName) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName));
}
