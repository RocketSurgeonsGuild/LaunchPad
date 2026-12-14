namespace Rocket.Surgery.LaunchPad.Foundation;

/// <summary>
///     Where the idempotency behavior keeps the response of each request it has answered, by its key. A Keryx host that references HybridCache
///     gets one that keeps them in HybridCache; an application registers its own to keep them elsewhere, for example in the same transaction as
///     its own data, and it replaces the default.
/// </summary>
/// <remarks>
///     The entries are opaque: the behavior writes them through the application's JSON options and reads them back the same way. The key already
///     names the operation and the caller (<see cref="IIdempotencyScope" />), so the keys of two operations, or of two callers, never collide.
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
}
