using System.Text;

using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     The default <see cref="IIdempotencyStore" />: keeps the entries of the idempotency behavior in HybridCache, a response for
///     <see cref="IdempotencyOptions.Expiration" /> and a key in use for <see cref="IdempotencyOptions.InUseExpiration" />. An entry can be evicted, or lost when the process restarts, and a retry after that runs the
///     handler again: the store narrows the window for a double run and does not close it. An application that needs it closed registers its
///     own store, which replaces this one.
/// </summary>
/// <remarks>
///     A Keryx host that references Microsoft.Extensions.Caching.Hybrid registers it, as a singleton: of two requests with one key, an instance of
///     it lets one begin.
/// </remarks>
/// <param name="cache">The cache.</param>
/// <param name="distributed">
///     The distributed cache behind it, if there is one, whose entries count before those in memory. HybridCache doesn't say that it could not read
///     it, so the store asks it too when a key is new.
/// </param>
/// <param name="logger">Where to say so.</param>
/// <param name="maximumPayloadBytes">
///     How large an entry the cache takes, <c>HybridCacheOptions.MaximumPayloadBytes</c>: HybridCache doesn't say either that it left out one that is
///     larger.
/// </param>
[PublicAPI]
public sealed class HybridCacheIdempotencyStore(
    HybridCache cache,
    IDistributedCache? distributed = null,
    ILogger<HybridCacheIdempotencyStore>? logger = null,
    long? maximumPayloadBytes = null
) : IIdempotencyStore
{
    // Only reads: a key with no entry stays without one, and is answered with null. The null of a factory would come back as an empty array. What
    // the distributed cache has is not kept in memory either: it is another instance's entry, which that one replaces or removes without telling.
    private static readonly HybridCacheEntryOptions _readOnly = new()
    {
        Flags = HybridCacheEntryFlags.DisableUnderlyingData | HybridCacheEntryFlags.DisableLocalCacheWrite | HybridCacheEntryFlags.DisableDistributedCacheWrite,
    };

    // What the instances share. An entry in this one's memory is what it wrote last, and another instance may have changed it since.
    private static readonly HybridCacheEntryOptions _readShared = new() { Flags = _readOnly.Flags | HybridCacheEntryFlags.DisableLocalCacheRead };

    // More than HybridCache writes around an entry beside its key.
    private const int PayloadHeaderLength = 128;

    // HybridCache can't add an entry only where there is none, so everything about one key happens one after another. Reads are among it: HybridCache
    // has a read join one that is under way, and one that began before an entry was added would say that there is none.
    private readonly Dictionary<string, Turn> _turns = [with(StringComparer.Ordinal)];

    /// <inheritdoc />
    public async ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        // Without the cast, null is an empty ReadOnlyMemory and not a missing one, as an array converts to it.
        return await ReadAsync(key, cancellationToken).ConfigureAwait(false) is { } entry ? new ReadOnlyMemory<byte>(entry) : (ReadOnlyMemory<byte>?)null;
    }

    /// <inheritdoc />
    /// <remarks>Across processes two requests can still both begin: HybridCache has no way to add an entry only where there is none.</remarks>
    public async ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        var asked = AskDistributedCacheAsync(key, cancellationToken);
        var existing = await ReadAsync(key, cancellationToken).ConfigureAwait(false);
        var isThere = await asked.ConfigureAwait(false);
        if (existing is not null) return false;
        if (isThere) IdempotencyLog.EntryNotTaken(logger!);

        // From here on the caller's token is left out: canceled halfway, this could throw with the entry added, and nobody would remove it.
        await WriteAsync(key, entry, expiration, CancellationToken.None).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    /// <remarks>Across processes two requests can still both replace it, when they do so at the same moment.</remarks>
    /// <exception cref="InvalidOperationException">The entry is larger than the cache allows. What was stored for the key stays.</exception>
    public async ValueTask<bool> TryReplaceAsync(
        string key,
        ReadOnlyMemory<byte> current,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default
    )
    {
        ThrowIfTooLarge(key, entry);
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        if (await ReadAsync(key, cancellationToken).ConfigureAwait(false) is not { } existing || !current.Span.SequenceEqual(existing)) return false;

        await WriteAsync(key, entry, expiration, CancellationToken.None).ConfigureAwait(false);
        return true;
    }

    /// <inheritdoc />
    /// <remarks>Across processes the entry can still be another one by the time it is removed, when it is replaced at the same moment.</remarks>
    public async ValueTask<bool> TryRemoveAsync(string key, ReadOnlyMemory<byte> current, CancellationToken cancellationToken = default)
    {
        using var turn = await TurnAsync(key, cancellationToken).ConfigureAwait(false);
        if (await ReadAsync(key, cancellationToken).ConfigureAwait(false) is not { } existing || !current.Span.SequenceEqual(existing)) return false;

        await cache.RemoveAsync(Key(key), CancellationToken.None).ConfigureAwait(false);
        return true;
    }

    // HybridCache writes the key and a few numbers around an entry, and doesn't read back what is too large with them.
    private void ThrowIfTooLarge(string key, ReadOnlyMemory<byte> entry)
    {
        var size = entry.Length + Encoding.UTF8.GetByteCount(Key(key)) + PayloadHeaderLength;
        if (size > maximumPayloadBytes)
            throw new InvalidOperationException($"The entry takes up to {size} bytes with its key, and HybridCacheOptions.MaximumPayloadBytes allows {maximumPayloadBytes}.");
    }

    // The application's own entries share the cache: LaunchPad's are kept apart by a prefix.
    private static string Key(string key) => string.Concat("launchpad-idempotency:", key);

    // The distributed cache comes first, and what this instance remembers counts where that has nothing or can't be reached.
    private async ValueTask<byte[]?> ReadAsync(string key, CancellationToken cancellationToken) =>
        ( distributed is null ? null : await ReadAsync(key, _readShared, cancellationToken).ConfigureAwait(false) )
     ?? await ReadAsync(key, _readOnly, cancellationToken).ConfigureAwait(false);

    private ValueTask<byte[]?> ReadAsync(string key, HybridCacheEntryOptions options, CancellationToken cancellationToken) =>
        cache.GetOrCreateAsync(Key(key), static _ => ValueTask.FromResult<byte[]?>(null), options, cancellationToken: cancellationToken);

    private ValueTask WriteAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken) =>
        cache.SetAsync(
            Key(key),
            entry.ToArray(),
            // No flags, or those the application chose for its own entries would count.
            new() { Expiration = expiration, LocalCacheExpiration = expiration, Flags = HybridCacheEntryFlags.None },
            cancellationToken: cancellationToken
        );

    // Whether it has an entry. Only HybridCache can read it: it knows whether it still counts.
    private async Task<bool> AskDistributedCacheAsync(string key, CancellationToken cancellationToken)
    {
        if (distributed is null || logger is null) return false;
        try
        {
            return await distributed.GetAsync(Key(key), cancellationToken).ConfigureAwait(false) is not null;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            IdempotencyLog.KeyNotChecked(logger, exception);
            return false;
        }
    }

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

    private readonly struct Held(HybridCacheIdempotencyStore store, string key, Turn turn) : IDisposable
    {
        public void Dispose()
        {
            turn.Gate.Release();
            store.Leave(key, turn);
        }
    }
}
