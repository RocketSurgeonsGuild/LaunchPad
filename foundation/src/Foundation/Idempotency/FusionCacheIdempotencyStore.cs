using Microsoft.Extensions.Logging;

using ZiggyCreatures.Caching.Fusion;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The default <see cref="IIdempotencyStore" />: keeps the entries of the idempotency behavior in a FusionCache of its own, a response for
///     <see cref="IdempotencyOptions.Expiration" /> and a key in use for <see cref="IdempotencyOptions.InUseExpiration" />. An entry can be evicted,
///     or lost when the process restarts, and a retry after that runs the handler again: the store narrows the window for a double run and does not
///     close it. An application that needs it closed registers its own store, which replaces this one.
/// </summary>
/// <remarks>
///     <see cref="Joints.IdempotencyStoreJoint" /> registers it in every application, as a singleton: of two requests with one key, an instance of
///     it lets one begin. Its cache is the one named <see cref="CacheName" />, which has the distributed cache the application registered, if any,
///     and nothing else of the application's own FusionCache: neither its serializer nor its default entry options.
/// </remarks>
/// <param name="cache">The cache named <see cref="CacheName" />.</param>
/// <param name="logger">Where to say that the distributed cache could not be read.</param>
[PublicAPI]
public sealed class FusionCacheIdempotencyStore(IFusionCache cache, ILogger<FusionCacheIdempotencyStore> logger) : IIdempotencyStore
{
    /// <summary>The name of the FusionCache that has the entries.</summary>
    public const string CacheName = "LaunchPad.Idempotency";

    // What the instances share, which comes first: an entry in this one's memory is what it wrote last, and another instance may have changed it
    // since. What is read is not kept in memory either: it is another instance's entry, which that one replaces or removes without telling.
    // FusionCache would go on without a word where the distributed cache can't be read, so it is told to say so.
    private static readonly FusionCacheEntryOptions _readShared = new()
    {
        SkipMemoryCacheRead = true,
        SkipMemoryCacheWrite = true,
        ReThrowDistributedCacheExceptions = true,
        ReThrowSerializationExceptions = true,
    };

    // What this instance remembers, which counts where the distributed cache has nothing or can't be reached.
    private static readonly FusionCacheEntryOptions _readOwn = new() { SkipDistributedCacheRead = true, SkipDistributedCacheWrite = true };

    // FusionCache can't add an entry only where there is none, so everything about one key happens one after another, reads among it: one that
    // began before an entry was added would say that there is none.
    private readonly Dictionary<string, Turn> _turns = [with(StringComparer.Ordinal)];

    /// <inheritdoc />
    public async ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        // Without the cast, null is an empty ReadOnlyMemory and not a missing one, as an array converts to it.
        return await ReadAsync(key, false, cancellationToken).ConfigureAwait(false) is { } entry ? new ReadOnlyMemory<byte>(entry) : (ReadOnlyMemory<byte>?)null;
    }

    /// <inheritdoc />
    /// <remarks>Across processes two requests can still both begin: a cache has no way to add an entry only where there is none.</remarks>
    public async ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        // A key that is new is where it matters that the distributed cache wasn't asked, and is said once for a request.
        if (await ReadAsync(key, true, cancellationToken).ConfigureAwait(false) is { }) return false;

        // From here on the caller's token is left out: canceled halfway, this could throw with the entry added, and nobody would remove it.
        await WriteAsync(key, entry, expiration).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    /// <remarks>Across processes two requests can still both replace it, when they do so at the same moment.</remarks>
    public async ValueTask<bool> TryReplaceAsync(
        string key,
        ReadOnlyMemory<byte> current,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default
    )
    {
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        if (await ReadAsync(key, false, cancellationToken).ConfigureAwait(false) is not { } existing || !current.Span.SequenceEqual(existing)) return false;

        await WriteAsync(key, entry, expiration).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    /// <remarks>Across processes the entry can still be another one by the time it is removed, when it is replaced at the same moment.</remarks>
    public async ValueTask<bool> TryRemoveAsync(string key, ReadOnlyMemory<byte> current, CancellationToken cancellationToken = default)
    {
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        if (await ReadAsync(key, false, cancellationToken).ConfigureAwait(false) is not { } existing || !current.Span.SequenceEqual(existing)) return false;

        await cache.RemoveAsync(key, new FusionCacheEntryOptions(), CancellationToken.None).ConfigureAwait(false);
        return true;
    }

    private async ValueTask<byte[]?> ReadAsync(string key, bool warn, CancellationToken cancellationToken)
    {
        if (cache.HasDistributedCache)
        {
            try
            {
                var shared = await cache.TryGetAsync<byte[]>(key, _readShared, cancellationToken).ConfigureAwait(false);
                if (shared.HasValue) return shared.Value;
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                if (warn) IdempotencyLog.KeyNotChecked(logger, exception);
            }
        }

        var own = await cache.TryGetAsync<byte[]>(key, _readOwn, cancellationToken).ConfigureAwait(false);
        return own.HasValue ? own.Value : null;
    }

    // Options of its own each time, so that none of the cache's defaults count. A distributed cache that doesn't take the entry doesn't fail the
    // request: this instance remembers it.
    private ValueTask WriteAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration) =>
        cache.SetAsync(key, entry.ToArray(), new FusionCacheEntryOptions { Duration = expiration }, CancellationToken.None);

    private async ValueTask<Held> TurnAsync(string key, CancellationToken cancellationToken)
    {
        Turn? turn;
        lock (_turns)
        {
            if (!_turns.TryGetValue(key, out turn)) _turns.Add(key, turn = new());
            turn.Users++;
        }

        try
        {
            await turn.Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            Leave(key, turn);
            throw;
        }

        return new(this, key, turn);
    }

    private void Leave(string key, Turn turn)
    {
        lock (_turns)
        {
            if (--turn.Users > 0) return;
            _turns.Remove(key);
        }

        turn.Gate.Dispose();
    }

    private sealed class Turn
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public int Users { get; set; }
    }

    private readonly struct Held(FusionCacheIdempotencyStore store, string key, Turn turn) : IDisposable
    {
        public void Dispose()
        {
            turn.Gate.Release();
            store.Leave(key, turn);
        }
    }
}
