using Microsoft.Extensions.Caching.Hybrid;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The default <see cref="IIdempotencyStore" />: keeps the responses the idempotency behavior stores in HybridCache, for
///     <see cref="IdempotencyOptions.Expiration" />. An entry can be evicted, or lost when the process restarts, and a retry after that runs the
///     handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its
///     own store, which replaces this one.
/// </summary>
/// <remarks>A Keryx host that references Microsoft.Extensions.Caching.Hybrid registers it.</remarks>
/// <param name="cache">The cache.</param>
[PublicAPI]
public sealed class HybridCacheIdempotencyStore(HybridCache cache) : IIdempotencyStore
{
    // Only reads: a key with no entry stays without one, and is answered with null. The null of a factory would come back as an empty array.
    private static readonly HybridCacheEntryOptions _readOnly = new()
    {
        Flags = HybridCacheEntryFlags.DisableUnderlyingData | HybridCacheEntryFlags.DisableLocalCacheWrite | HybridCacheEntryFlags.DisableDistributedCacheWrite,
    };

    /// <inheritdoc />
    public async ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var entry = await cache
                         .GetOrCreateAsync(Key(key), static _ => ValueTask.FromResult<byte[]?>(null), _readOnly, cancellationToken: cancellationToken)
                         .ConfigureAwait(false);
        // Without the cast, null is an empty ReadOnlyMemory and not a missing one, as an array converts to it.
        return entry is null ? (ReadOnlyMemory<byte>?)null : new ReadOnlyMemory<byte>(entry);
    }

    /// <inheritdoc />
    public ValueTask SetAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default) =>
        cache.SetAsync(Key(key), entry.ToArray(), KeptFor(expiration), cancellationToken: cancellationToken);

    /// <inheritdoc />
    /// <remarks>
    ///     HybridCache has no add-if-absent: the entry is created through GetOrCreateAsync, whose factory runs once for concurrent callers of a key
    ///     in this process, and only when the cache has no entry. Across processes two requests can still both begin.
    /// </remarks>
    public async ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // From here on the caller's token is left out: canceled halfway, this could throw with the entry added, and nobody would remove it.
        var adding = new Adding(entry.ToArray());
        await cache
             .GetOrCreateAsync(
                  Key(key),
                  adding,
                  static (state, _) =>
                  {
                      state.Added = true;
                      return ValueTask.FromResult(state.Entry);
                  },
                  new() { Expiration = expiration, LocalCacheExpiration = expiration, Flags = HybridCacheEntryFlags.DisableDistributedCacheWrite },
                  cancellationToken: CancellationToken.None
              )
             .ConfigureAwait(false);
        if (!adding.Added) return false;

        // GetOrCreateAsync writes to a distributed cache after it has returned, which could be after the answer was stored or the key released.
        await SetAsync(key, entry, expiration, CancellationToken.None).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) => cache.RemoveAsync(Key(key), cancellationToken);

    // The application's own entries share the cache: LaunchPad's are kept apart by a prefix.
    private static string Key(string key) => string.Concat("launchpad-idempotency:", key);

    private static HybridCacheEntryOptions KeptFor(TimeSpan expiration) => new() { Expiration = expiration, LocalCacheExpiration = expiration };

    private sealed class Adding(byte[] entry)
    {
        public byte[] Entry { get; } = entry;
        public bool Added { get; set; }
    }
}
