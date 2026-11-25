namespace JsonSchemaSimilarity.Blaze;

/// <summary>
/// Settings for the Blaze canonicalize wrapper.
/// </summary>
public sealed class BlazeCanonicalizerOptions
{
    /// <summary>
    /// The placeholder in <see cref="Arguments"/> that the process runner
    /// replaces with the quoted path of the temporary schema file.
    /// </summary>
    public const string InputPlaceholder = "{input}";

    /// <summary>
    /// The draft $schema values supported by default. This follows the report
    /// from Juan: the nodes and edges form is done on Blaze main for Draft 3
    /// and Draft 4, and Draft 6 is in a pull request.
    /// </summary>
    public static IReadOnlyList<string> DefaultSupportedDrafts { get; } = new[]
    {
        "http://json-schema.org/draft-03/schema",
        "http://json-schema.org/draft-04/schema",
    };

    private IReadOnlyList<string> _supportedDrafts = DefaultSupportedDrafts;

    /// <summary>Gets or sets the path of the Blaze canonicalize executable.</summary>
    public string ExecutablePath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the argument template passed to the executable. The
    /// default follows run_all.sh: the tool is called with the path of one
    /// schema file and no other flags. <see cref="InputPlaceholder"/> is
    /// replaced by the quoted schema file path. When the template does not
    /// contain the placeholder, the template is used as is and no schema path
    /// is passed. An empty template falls back to the run_all.sh shape.
    /// </summary>
    public string Arguments { get; set; } = InputPlaceholder;

    /// <summary>
    /// Gets or sets the time allowed for one canonicalize run. The default is
    /// 30 seconds.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets or sets the supported draft $schema values. Comparison ignores a
    /// trailing "#" and treats http and https the same, and ignores case.
    /// </summary>
    public IReadOnlyList<string> SupportedDrafts
    {
        get => _supportedDrafts;
        set => _supportedDrafts = value ?? Array.Empty<string>();
    }

    /// <summary>
    /// Gets or sets the optional Blaze commit text carried into the
    /// canonicalization result.
    /// </summary>
    public string? BlazeCommit { get; set; }
}
