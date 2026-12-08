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
    /// The draft $schema values supported by default. This list follows the
    /// verification run against the pinned Blaze binary: the 28 stored fixtures
    /// in docs/research/blaze-canonicalization/schemas, which cover Draft 3,
    /// Draft 4, Draft 6, Draft 7, 2019-09, and 2020-12, all canonicalized and
    /// matched the stored output. See docs/design/blaze-integration-options.md,
    /// section 7.1. Comparison ignores the scheme, a trailing "#", and case.
    /// </summary>
    public static IReadOnlyList<string> DefaultSupportedDrafts { get; } = new[]
    {
        "http://json-schema.org/draft-03/schema",
        "http://json-schema.org/draft-04/schema",
        "http://json-schema.org/draft-06/schema",
        "http://json-schema.org/draft-07/schema",
        "https://json-schema.org/draft/2019-09/schema",
        "https://json-schema.org/draft/2020-12/schema",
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
