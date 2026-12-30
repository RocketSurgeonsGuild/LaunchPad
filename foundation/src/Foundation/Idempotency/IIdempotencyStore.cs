namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Where the idempotency behavior keeps the response of each request it has answered, by its key. A Keryx host that references HybridCache
///     gets one that keeps them in HybridCache; an application registers its own to keep them elsewhere, for example in the same transaction as
///     its own data, and it replaces the default.
/// </summary>
/// <remarks>
///     The behavior adds an entry with <see cref="TryAddAsync" /> when a request with a new key begins, which marks the key in use, replaces it
///     with <see cref="SetAsync" /> when the request is answered, and removes it with <see cref="RemoveAsync" /> when the handler throws or
///     refuses the caller, so a retry runs. It replaces an entry it can't read, an earlier version's for example, with
///     <see cref="TryReplaceAsync" />. That a handler runs once is up to these two methods: a store where they are atomic for every instance of the
///     application, as a unique key of a database makes them, keeps that promise across instances.
///     <para>
///         The entries are opaque: the behavior writes them through the application's JSON options and reads them back the same way. The key
///         already names the operation and the caller (<see cref="IIdempotencyScope" />), so the keys of two operations, or of two callers, never
///         collide. It has 450 characters at most, none of which is a control character: a longer one is replaced by its hash.
///     </para>
/// </remarks>
[PublicAPI]
public interface IIdempotencyStore
{
    /// <summary>The entry stored for a key, or null when there is none.</summary>
    /// <param name="key">The key: the operation's name, then the caller's scope when there is one, then the key the caller sent.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entry, or null.</returns>
    ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Stores the entry of a key, for as long as <paramref name="expiration" /> says.</summary>
    /// <param name="key">The key: the operation's name, then the caller's scope when there is one, then the key the caller sent.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="expiration">How long to keep it: <see cref="IdempotencyOptions.Expiration" />.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the entry is stored.</returns>
    ValueTask SetAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default);

    /// <summary>Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.</summary>
    /// <param name="key">The key, the operation's name in front of the caller's.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="expiration">How long to keep it: <see cref="IdempotencyOptions.Expiration" />.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the entry was stored: false when the key already had one.</returns>
    ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Replaces the entry of a key only while it is still the one that was read, so of two requests that find the same entry they can't read, one
    ///     runs.
    /// </summary>
    /// <param name="key">The key, the operation's name in front of the caller's.</param>
    /// <param name="current">The entry that was read: another one is left alone.</param>
    /// <param name="entry">The entry to put in its place.</param>
    /// <param name="expiration">How long to keep it: <see cref="IdempotencyOptions.Expiration" />.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the entry was replaced: false when the key has another one by now, or none.</returns>
    ValueTask<bool> TryReplaceAsync(
        string key,
        ReadOnlyMemory<byte> current,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default
    );

    /// <summary>Removes the entry of a key, if it has one.</summary>
    /// <param name="key">The key, the operation's name in front of the caller's.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that completes when the entry is removed.</returns>
    ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default);
}
