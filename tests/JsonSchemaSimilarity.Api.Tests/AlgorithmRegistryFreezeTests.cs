using JsonSchemaSimilarity.Api.Infrastructure;
using JsonSchemaSimilarity.Core.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace JsonSchemaSimilarity.Api.Tests;

public class AlgorithmRegistryFreezeTests
{
    private static AlgorithmRegistry CreateRegistry(
        out IFingerprinter defaultFingerprinter,
        out ISimilarityComparer defaultComparer)
    {
        defaultFingerprinter = new StubFingerprinter(
            FingerprintResult.Success(new StubFingerprint("default-token")));
        defaultComparer = new StubSimilarityComparer(SimilarityResult.Success(7m));
        return new AlgorithmRegistry(defaultFingerprinter, defaultComparer);
    }

    [Fact]
    public void Register_BeforeFreeze_AddsAlgorithm()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);
        IFingerprinter fingerprinter = new StubFingerprinter(
            FingerprintResult.Success(new StubFingerprint("extra-token")));
        ISimilarityComparer comparer = new StubSimilarityComparer(SimilarityResult.Success(9m));

        registry.Register("extra", fingerprinter, comparer);

        Assert.True(registry.TryResolve("extra", out IFingerprinter resolvedFingerprinter, out ISimilarityComparer resolvedComparer));
        Assert.Same(fingerprinter, resolvedFingerprinter);
        Assert.Same(comparer, resolvedComparer);
    }

    [Fact]
    public void Register_AfterFreeze_ThrowsInvalidOperationException()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);
        registry.Freeze();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() =>
            registry.Register(
                "extra",
                new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("extra-token"))),
                new StubSimilarityComparer(SimilarityResult.Success(9m))));

        Assert.Contains("frozen", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Freeze_CalledTwice_IsIdempotent()
    {
        AlgorithmRegistry registry = CreateRegistry(out _, out _);

        registry.Freeze();
        registry.Freeze();

        Assert.True(registry.IsFrozen);
        Assert.Equal(new[] { AlgorithmRegistry.DefaultName }, registry.Names.ToArray());
        Assert.Throws<InvalidOperationException>(() =>
            registry.Register(
                "extra",
                new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("extra-token"))),
                new StubSimilarityComparer(SimilarityResult.Success(9m))));
    }

    [Fact]
    public void TryResolveAndNames_AfterFreeze_StillWork()
    {
        AlgorithmRegistry registry = CreateRegistry(out IFingerprinter defaultFingerprinter, out ISimilarityComparer defaultComparer);
        IFingerprinter extraFingerprinter = new StubFingerprinter(
            FingerprintResult.Success(new StubFingerprint("extra-token")));
        ISimilarityComparer extraComparer = new StubSimilarityComparer(SimilarityResult.Success(9m));
        registry.Register("extra", extraFingerprinter, extraComparer);

        registry.Freeze();

        Assert.Contains(AlgorithmRegistry.DefaultName, registry.Names);
        Assert.Contains("extra", registry.Names);

        Assert.True(registry.TryResolve(null, out IFingerprinter resolvedDefaultFingerprinter, out ISimilarityComparer resolvedDefaultComparer));
        Assert.Same(defaultFingerprinter, resolvedDefaultFingerprinter);
        Assert.Same(defaultComparer, resolvedDefaultComparer);

        Assert.True(registry.TryResolve("extra", out IFingerprinter resolvedExtraFingerprinter, out ISimilarityComparer resolvedExtraComparer));
        Assert.Same(extraFingerprinter, resolvedExtraFingerprinter);
        Assert.Same(extraComparer, resolvedExtraComparer);

        Assert.False(registry.TryResolve("missing", out _, out _));
    }

    [Fact]
    public void TryResolve_InParallelAfterFreeze_AllCallsSucceed()
    {
        AlgorithmRegistry registry = CreateRegistry(out IFingerprinter defaultFingerprinter, out ISimilarityComparer defaultComparer);
        IFingerprinter extraFingerprinter = new StubFingerprinter(
            FingerprintResult.Success(new StubFingerprint("extra-token")));
        ISimilarityComparer extraComparer = new StubSimilarityComparer(SimilarityResult.Success(9m));
        registry.Register("extra", extraFingerprinter, extraComparer);
        registry.Freeze();

        int failures = 0;

        Parallel.For(0, 5000, i =>
        {
            bool useExtra = i % 2 == 0;
            string name = useExtra ? "extra" : AlgorithmRegistry.DefaultName;

            if (!registry.TryResolve(name, out IFingerprinter fingerprinter, out ISimilarityComparer comparer) ||
                !ReferenceEquals(fingerprinter, useExtra ? extraFingerprinter : defaultFingerprinter) ||
                !ReferenceEquals(comparer, useExtra ? extraComparer : defaultComparer))
            {
                Interlocked.Increment(ref failures);
            }
        });

        Assert.Equal(0, failures);
    }

    [Fact]
    public void RegistryFromApplicationServices_IsFrozen()
    {
        using var factory = new WebApplicationFactory<Program>();
        _ = factory.CreateClient();

        AlgorithmRegistry registry = factory.Services.GetRequiredService<AlgorithmRegistry>();

        Assert.True(registry.IsFrozen);
        Assert.Throws<InvalidOperationException>(() =>
            registry.Register(
                "extra",
                new StubFingerprinter(FingerprintResult.Success(new StubFingerprint("extra-token"))),
                new StubSimilarityComparer(SimilarityResult.Success(9m))));
    }
}
