using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Infrastructure;

/// <summary>
/// A small startup-time registry that maps an algorithm name to the
/// fingerprinter/comparer pair that implements it. Algorithms are registered at
/// startup and the registry is then frozen with <see cref="Freeze"/>, after
/// which it is read-only and safe for concurrent lookups at request time.
/// </summary>
public sealed class AlgorithmRegistry
{
    /// <summary>The name of the default algorithm.</summary>
    public const string DefaultName = "fake";

    private readonly Dictionary<string, (IFingerprinter Fingerprinter, ISimilarityComparer Comparer)> _algorithms =
        new(StringComparer.OrdinalIgnoreCase);

    private bool _isFrozen;

    /// <summary>
    /// Creates a registry whose default algorithm is backed by the supplied
    /// fingerprinter and comparer.
    /// </summary>
    public AlgorithmRegistry(IFingerprinter defaultFingerprinter, ISimilarityComparer defaultComparer)
    {
        ArgumentNullException.ThrowIfNull(defaultFingerprinter);
        ArgumentNullException.ThrowIfNull(defaultComparer);

        _algorithms[DefaultName] = (defaultFingerprinter, defaultComparer);
    }

    /// <summary>Gets the names of all registered algorithms.</summary>
    public IReadOnlyCollection<string> Names => _algorithms.Keys;

    /// <summary>
    /// Gets a value indicating whether the registry has been frozen and can no
    /// longer accept new registrations.
    /// </summary>
    public bool IsFrozen => _isFrozen;

    /// <summary>
    /// Freezes the registry so that no further algorithms can be registered.
    /// Lookups remain available for concurrent use. Calling this method more
    /// than once has no additional effect.
    /// </summary>
    public void Freeze()
    {
        _isFrozen = true;
    }

    /// <summary>
    /// Registers an additional algorithm under <paramref name="name"/>. This is
    /// a startup-only operation; the registry must not be frozen.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the registry has already been frozen.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="name"/> is null, empty, or whitespace, or
    /// when an algorithm with the same name (case-insensitive) is already
    /// registered.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="fingerprinter"/> or
    /// <paramref name="comparer"/> is null.
    /// </exception>
    public void Register(string name, IFingerprinter fingerprinter, ISimilarityComparer comparer)
    {
        if (_isFrozen)
        {
            throw new InvalidOperationException(
                "The algorithm registry is frozen; no further registrations are allowed.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(fingerprinter);
        ArgumentNullException.ThrowIfNull(comparer);

        if (_algorithms.ContainsKey(name))
        {
            throw new ArgumentException(
                $"An algorithm named '{name}' is already registered.",
                nameof(name));
        }

        _algorithms[name] = (fingerprinter, comparer);
    }

    /// <summary>
    /// Resolves the fingerprinter/comparer pair for <paramref name="name"/>.
    /// A null, empty, or whitespace name resolves to the default algorithm.
    /// </summary>
    /// <returns>
    /// <c>true</c> when the name (or the default) is registered; otherwise
    /// <c>false</c>, with both out parameters set to <c>null!</c>.
    /// </returns>
    public bool TryResolve(
        string? name,
        out IFingerprinter fingerprinter,
        out ISimilarityComparer comparer)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            name = DefaultName;
        }

        if (_algorithms.TryGetValue(name, out (IFingerprinter Fingerprinter, ISimilarityComparer Comparer) entry))
        {
            fingerprinter = entry.Fingerprinter;
            comparer = entry.Comparer;
            return true;
        }

        fingerprinter = null!;
        comparer = null!;
        return false;
    }
}