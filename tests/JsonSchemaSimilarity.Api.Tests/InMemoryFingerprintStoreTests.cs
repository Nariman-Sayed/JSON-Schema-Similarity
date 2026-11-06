using JsonSchemaSimilarity.Api.Infrastructure;

namespace JsonSchemaSimilarity.Api.Tests;

public class InMemoryFingerprintStoreTests
{
    private static InMemoryFingerprintStore CreateStore(
        int maxEntries = 100,
        long maxTotalBytes = 1_000_000,
        long maxEntryBytes = 1_000_000) =>
        new(new FingerprintStoreOptions
        {
            MaxEntries = maxEntries,
            MaxTotalBytes = maxTotalBytes,
            MaxEntryBytes = maxEntryBytes
        });

    [Fact]
    public void AddGetAndDelete_WorkTogether()
    {
        InMemoryFingerprintStore store = CreateStore();
        DateTimeOffset before = DateTimeOffset.UtcNow;

        FingerprintStoreAddResult result = store.TryAdd(
            new StubFingerprint("value"),
            "fake",
            5,
            out FingerprintEntry? entry);

        Assert.Equal(FingerprintStoreAddResult.Added, result);
        Assert.NotNull(entry);
        Assert.NotEqual(Guid.Empty, entry!.Id);
        Assert.Equal("fake", entry.Algorithm);
        Assert.Equal(5, entry.SizeBytes);
        Assert.InRange(entry.CreatedUtc, before, DateTimeOffset.UtcNow);

        Assert.True(store.TryGet(entry.Id, out FingerprintEntry? fetched));
        Assert.Equal(entry, fetched);

        Assert.True(store.Remove(entry.Id));
        Assert.False(store.TryGet(entry.Id, out _));
        Assert.False(store.Remove(entry.Id));
    }

    [Fact]
    public void GetAndRemove_UnknownId_ReturnFalse()
    {
        InMemoryFingerprintStore store = CreateStore();

        Assert.False(store.TryGet(Guid.NewGuid(), out FingerprintEntry? entry));
        Assert.Null(entry);
        Assert.False(store.Remove(Guid.NewGuid()));
    }

    [Fact]
    public void Add_SameFingerprintTwice_CreatesSeparateEntries()
    {
        InMemoryFingerprintStore store = CreateStore();

        store.TryAdd(new StubFingerprint("same"), "fake", 4, out FingerprintEntry? first);
        store.TryAdd(new StubFingerprint("same"), "fake", 4, out FingerprintEntry? second);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotEqual(first!.Id, second!.Id);
    }

    [Fact]
    public void Add_EntryLimitReached_RejectsNewEntryAndKeepsExistingOnes()
    {
        InMemoryFingerprintStore store = CreateStore(maxEntries: 2);

        store.TryAdd(new StubFingerprint("a"), "fake", 1, out FingerprintEntry? first);
        store.TryAdd(new StubFingerprint("b"), "fake", 1, out FingerprintEntry? second);
        FingerprintStoreAddResult third = store.TryAdd(
            new StubFingerprint("c"),
            "fake",
            1,
            out FingerprintEntry? rejected);

        Assert.Equal(FingerprintStoreAddResult.Full, third);
        Assert.Null(rejected);
        Assert.True(store.TryGet(first!.Id, out _));
        Assert.True(store.TryGet(second!.Id, out _));
    }

    [Fact]
    public void Add_TotalSizeLimitReached_RejectsNewEntry()
    {
        InMemoryFingerprintStore store = CreateStore(maxTotalBytes: 10, maxEntryBytes: 10);

        Assert.Equal(
            FingerprintStoreAddResult.Added,
            store.TryAdd(new StubFingerprint("a"), "fake", 6, out _));
        Assert.Equal(
            FingerprintStoreAddResult.Full,
            store.TryAdd(new StubFingerprint("b"), "fake", 5, out FingerprintEntry? rejected));

        Assert.Null(rejected);
        Assert.Equal(
            FingerprintStoreAddResult.Added,
            store.TryAdd(new StubFingerprint("c"), "fake", 4, out _));
        Assert.Equal(
            FingerprintStoreAddResult.Full,
            store.TryAdd(new StubFingerprint("d"), "fake", 1, out _));
    }

    [Fact]
    public void Add_EntryAbovePerEntryLimit_ReturnsEntryTooLarge()
    {
        InMemoryFingerprintStore store = CreateStore(maxEntryBytes: 5);

        FingerprintStoreAddResult result = store.TryAdd(
            new StubFingerprint("oversized"),
            "fake",
            6,
            out FingerprintEntry? rejected);

        Assert.Equal(FingerprintStoreAddResult.EntryTooLarge, result);
        Assert.Null(rejected);
        Assert.Equal(
            FingerprintStoreAddResult.Added,
            store.TryAdd(new StubFingerprint("fits"), "fake", 5, out _));
    }

    [Fact]
    public void Remove_AfterStoreIsFull_AllowsAnotherAdd()
    {
        InMemoryFingerprintStore store = CreateStore(maxEntries: 1);

        store.TryAdd(new StubFingerprint("a"), "fake", 1, out FingerprintEntry? first);
        Assert.Equal(
            FingerprintStoreAddResult.Full,
            store.TryAdd(new StubFingerprint("b"), "fake", 1, out _));

        Assert.True(store.Remove(first!.Id));
        Assert.Equal(
            FingerprintStoreAddResult.Added,
            store.TryAdd(new StubFingerprint("b"), "fake", 1, out _));
    }

    [Fact]
    public void ParallelAdds_WithSmallEntryLimit_StoreExactlyTheLimit()
    {
        const int maxEntries = 10;
        InMemoryFingerprintStore store = CreateStore(maxEntries: maxEntries);
        int added = 0;

        Parallel.For(0, 100, i =>
        {
            if (store.TryAdd(new StubFingerprint($"value-{i}"), "fake", 1, out _) ==
                FingerprintStoreAddResult.Added)
            {
                Interlocked.Increment(ref added);
            }
        });

        Assert.Equal(maxEntries, added);
    }
}
