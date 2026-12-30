namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Where the idempotency behavior keeps the response of each request it has answered, by its key. A Keryx host that references HybridCache
///     gets one that keeps them in HybridCache; an application registers its own to keep them elsewhere, for example in the same transaction as
///     its own data, and it replaces the default.
/// </summary>
/// <remarks>
///     The behavior adds an entry with <see cref="TryAddAsync" /> when a request with a new key begins, which marks the key in use, replaces it
///     with <see cref="TryReplaceAsync" /> when the request is answered, and removes it with <see cref="TryRemoveAsync" /> when the handler throws
///     or refuses the caller, so a retry runs. It replaces an entry it can't read, an earlier version's for example, the same way. No method
///     changes an entry without a condition, since the same request sent again may have put its own there. That a handler runs once is up to
///     them: a store where they are atomic for every instance of the application, as a unique key of a database and an update of the row with the
///     entry that was read make them, keeps that promise across instances.
///     <para>
///         An entry counts until its expiration and not a moment longer, for every method, whether or not it is still there: a row that only a
///         nightly job removes must not be found before that, or a key that a killed process left in use would stay so until the job runs.
///         <see cref="TryAddAsync" /> takes the place of such an entry.
///     </para>
///     <para>
///         The entries are opaque: the behavior writes them through the application's JSON options and reads them back the same way. The key
///         already names the operation and the caller (<see cref="IIdempotencyScope" />), so the keys of two operations, or of two callers, never
///         collide. It has 450 characters at most, none of which is a control character: a longer one is replaced by its hash.
///     </para>
/// </remarks>
[PublicAPI]
public interface IIdempotencyStore
{
    /// <summary>The entry stored for a key, or null when there is none or its time is over.</summary>
    /// <param name="key">The key: the operation's name, then the caller's scope when there is one, then the key the caller sent.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The entry, or null.</returns>
    ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Stores the entry of a key only when the key has none, so of two requests that begin at once with a key, one runs.</summary>
    /// <param name="key">The key, the operation's name in front of the caller's.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="expiration">
    ///     How long to keep it: <see cref="IdempotencyOptions.InUseExpiration" /> for a request that begins, <see cref="IdempotencyOptions.Expiration" />
    ///     for a response.
    /// </param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the entry was stored: false when the key already had one whose time isn't over.</returns>
    ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Replaces the entry of a key only while it is still the one given, so of two requests that find the same entry they can't read, one runs,
    ///     and the response of one never takes the place of another's.
    /// </summary>
    /// <param name="key">The key, the operation's name in front of the caller's.</param>
    /// <param name="current">The entry to replace: another one is left alone.</param>
    /// <param name="entry">The entry to put in its place.</param>
    /// <param name="expiration">How long to keep it, from now on, as for <see cref="TryAddAsync" />.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the entry was replaced: false when the key has another one by now, or none.</returns>
    ValueTask<bool> TryReplaceAsync(
        string key,
        ReadOnlyMemory<byte> current,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default
    );

    /// <summary>Removes the entry of a key only while it is still the one given: another one is that of the same request sent again.</summary>
    /// <param name="key">The key, the operation's name in front of the caller's.</param>
    /// <param name="current">The entry to remove: another one is left alone.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether the entry was removed: false when the key has another one by now, or none.</returns>
    ValueTask<bool> TryRemoveAsync(string key, ReadOnlyMemory<byte> current, CancellationToken cancellationToken = default);
}
