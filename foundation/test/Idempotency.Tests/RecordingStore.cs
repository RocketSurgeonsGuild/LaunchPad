using System.Collections.Concurrent;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.Tests;

/// <summary>An application's own store, which keeps the entries in memory and records how long each is to be kept.</summary>
public sealed class RecordingStore : IIdempotencyStore
{
    /// <summary>Throws for a cancelled token, as a database store does.</summary>
    public bool HonoursCancellation { get; init; }

    private readonly ConcurrentDictionary<string, (ReadOnlyMemory<byte> Entry, TimeSpan Expiration)> _entries = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, (ReadOnlyMemory<byte> Entry, TimeSpan Expiration)> Entries => _entries;

    public ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(_entries.TryGetValue(key, out var stored) ? stored.Entry : (ReadOnlyMemory<byte>?)null);

    public ValueTask SetAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        if (HonoursCancellation) cancellationToken.ThrowIfCancellationRequested();
        _entries[key] = (entry, expiration);
        return ValueTask.CompletedTask;
    }

    public ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(_entries.TryAdd(key, (entry, expiration)));

    public ValueTask<bool> TryReplaceAsync(
        string key,
        ReadOnlyMemory<byte> current,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default
    ) =>
        ValueTask.FromResult(
            _entries.TryGetValue(key, out var stored) && stored.Entry.Span.SequenceEqual(current.Span) && _entries.TryUpdate(key, (entry, expiration), stored)
        );

    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        if (HonoursCancellation) cancellationToken.ThrowIfCancellationRequested();
        _entries.TryRemove(key, out _);
        return ValueTask.CompletedTask;
    }
}
