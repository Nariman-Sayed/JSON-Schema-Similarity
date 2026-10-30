using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Core.Contracts;

namespace JsonSchemaSimilarity.Api.Tests;

public class AlgorithmRegistryUnitTests
{
    private static AlgorithmRegistry CreateRegistry(out IFingerprinter fingerprinter, out ISimilarityComparer comparer)
    {
        fingerprinter = new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("stub-token")));
        comparer = new StubSimilarityComparer(SimilarityResult.Success(7m));
        return new AlgorithmRegistry(fingerprinter, comparer);
    }

    [Fact]
    public void Constructor_RegistersDefaultAlgorithm()
    {
        AlgorithmRegistry registry = CreateRegistry(out IFingerprinter fingerprinter, out ISimilarityComparer comparer);

        Assert.True(registry.TryResolve(null, out IFingerprinter resolvedFingerprinter, out ISimilarityComparer resolvedComparer));
        Assert.Same(fingerprinter, resolvedFingerprinter);
        Assert.Same(comparer, resolvedComparer);
        Assert.Contains(AlgorithmRegistry.DefaultName, registry.Names);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public void TryResolve_NullOrBlankName_ReturnsDefault(string? name)
    {
        AlgorithmRegistry registry = CreateRegistry(out IFingerprinter fingerprinter, out ISimilarityComparer comparer);

        Assert.True(registry.TryResolve(name, out IFingerprinter resolvedFingerprinter, out ISimilarityComparer resolvedComparer));
        Assert.Same(fingerprinter, resolvedFingerprinter);
        Assert.Same(comparer, resolvedComparer);
    }

    [Fact]
    public void TryResolve_UnknownName_ReturnsFalseAndNullOuts()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);

        bool result = registry.TryResolve("does-not-exist", out IFingerprinter fingerprinter, out ISimilarityComparer comparer);

        Assert.False(result);
        Assert.Null(fingerprinter);
        Assert.Null(comparer);
    }

    [Theory]
    [InlineData("fake")]
    [InlineData("FAKE")]
    [InlineData("Fake")]
    public void TryResolve_IsCaseInsensitive(string name)
    {
        AlgorithmRegistry registry = CreateRegistry(out IFingerprinter fingerprinter, out ISimilarityComparer comparer);

        Assert.True(registry.TryResolve(name, out IFingerprinter resolvedFingerprinter, out ISimilarityComparer resolvedComparer));
        Assert.Same(fingerprinter, resolvedFingerprinter);
        Assert.Same(comparer, resolvedComparer);
    }

    [Fact]
    public void Register_DuplicateName_ThrowsArgumentException()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);

        Assert.Throws<ArgumentException>(() =>
            registry.Register(
                AlgorithmRegistry.DefaultName,
                new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("t"))),
                new StubSimilarityComparer(SimilarityResult.Success(1m))));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_BlankName_ThrowsArgumentException(string name)
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);

        Assert.Throws<ArgumentException>(() =>
            registry.Register(
                name,
                new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("t"))),
                new StubSimilarityComparer(SimilarityResult.Success(1m))));
    }

    [Fact]
    public void Register_NullName_ThrowsArgumentNullException()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);

        Assert.Throws<ArgumentNullException>(() =>
            registry.Register(
                null!,
                new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("t"))),
                new StubSimilarityComparer(SimilarityResult.Success(1m))));
    }

    [Fact]
    public void Register_NullFingerprinter_ThrowsArgumentNullException()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out ISimilarityComparer comparer);

        Assert.Throws<ArgumentNullException>(() =>
            registry.Register("extra", null!, comparer));
    }

    [Fact]
    public void Register_NullComparer_ThrowsArgumentNullException()
    {
        AlgorithmRegistry registry = CreateRegistry(out IFingerprinter fingerprinter, out _);

        Assert.Throws<ArgumentNullException>(() =>
            registry.Register("extra", fingerprinter, null!));
    }

    [Fact]
    public void Names_ContainsDefaultOnlyInitially()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);

        Assert.Equal(new[] { AlgorithmRegistry.DefaultName }, registry.Names.ToArray());
    }

    [Fact]
    public void Register_AddsNameAndResolves()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);
        IFingerprinter fingerprinter = new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("extra-token")));
        ISimilarityComparer comparer = new StubSimilarityComparer(SimilarityResult.Success(9m));

        registry.Register("Extra", fingerprinter, comparer);

        Assert.Contains("Extra", registry.Names);
        Assert.True(registry.TryResolve("extra", out IFingerprinter resolvedFingerprinter, out ISimilarityComparer resolvedComparer));
        Assert.Same(fingerprinter, resolvedFingerprinter);
        Assert.Same(comparer, resolvedComparer);
    }

    [Fact]
    public void DefaultName_IsFake()
    {
        Assert.Equal("fake", AlgorithmRegistry.DefaultName);
    }
}