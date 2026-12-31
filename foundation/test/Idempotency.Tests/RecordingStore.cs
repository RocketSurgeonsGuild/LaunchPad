using System.Collections.Concurrent;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.Tests;

/// <summary>An application's own store, which keeps the entries in memory and records how long each is to be kept.</summary>
public sealed class RecordingStore : IIdempotencyStore
{
    /// <summary>Throws for a cancelled token, as a database store does.</summary>
    public bool HonoursCancellation { get; init; }

    /// <summary>What it throws where a response is stored or a key released, as a database that went away does.</summary>
    public Exception? Failure { get; set; }

    /// <summary>What it throws after it added an entry, as a database whose answer gets lost does.</summary>
    public Exception? FailureAfterAdding { get; set; }

    /// <summary>What another request does once an entry was read.</summary>
    public Action? AfterGet { get; set; }

    /// <summary>The clock that ends an entry, if any does.</summary>
    public TimeProvider? Time { get; init; }

    private readonly ConcurrentDictionary<string, (ReadOnlyMemory<byte> Entry, TimeSpan Expiration)> _entries = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<TimeSpan> _expirations = new();
    private readonly ConcurrentDictionary<string, DateTimeOffset> _ends = new(StringComparer.Ordinal);

    /// <summary>How often it was asked for an entry.</summary>
    public int Asked => _asked;

    private int _asked;

    /// <summary>How long each entry was to be kept, in the order they came.</summary>
    public IReadOnlyCollection<TimeSpan> Expirations => _expirations;

    public IReadOnlyDictionary<string, (ReadOnlyMemory<byte> Entry, TimeSpan Expiration)> Entries => _entries;

    public ValueTask<ReadOnlyMemory<byte>?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _asked);
        End(key);
        var entry = _entries.TryGetValue(key, out var stored) ? stored.Entry : (ReadOnlyMemory<byte>?)null;
        AfterGet?.Invoke();
        return ValueTask.FromResult(entry);
    }

    /// <summary>Puts an entry there that no request of the test wrote.</summary>
    public void Put(string key, ReadOnlyMemory<byte> entry)
    {
        _ends.TryRemove(key, out _);
        _entries[key] = (entry, TimeSpan.FromHours(24));
    }

    public void Clear() => _entries.Clear();

    public ValueTask<bool> TryAddAsync(string key, ReadOnlyMemory<byte> entry, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        End(key);
        if (!_entries.TryAdd(key, (entry, expiration))) return ValueTask.FromResult(false);
        Begin(key, expiration);
        return FailureAfterAdding is { } ? throw FailureAfterAdding : ValueTask.FromResult(true);
    }

    public ValueTask<bool> TryReplaceAsync(
        string key,
        ReadOnlyMemory<byte> current,
        ReadOnlyMemory<byte> entry,
        TimeSpan expiration,
        CancellationToken cancellationToken = default
    )
    {
        if (HonoursCancellation) cancellationToken.ThrowIfCancellationRequested();
        if (Failure is { }) throw Failure;
        End(key);
        if (!_entries.TryGetValue(key, out var stored) || !stored.Entry.Span.SequenceEqual(current.Span) || !_entries.TryUpdate(key, (entry, expiration), stored)) return ValueTask.FromResult(false);
        Begin(key, expiration);
        return ValueTask.FromResult(true);
    }

    public ValueTask<bool> TryRemoveAsync(string key, ReadOnlyMemory<byte> current, CancellationToken cancellationToken = default)
    {
        if (HonoursCancellation) cancellationToken.ThrowIfCancellationRequested();
        if (Failure is { }) throw Failure;
        End(key);
        return ValueTask.FromResult(_entries.TryGetValue(key, out var stored) && stored.Entry.Span.SequenceEqual(current.Span) && _entries.TryRemove(new(key, stored)));
    }

    private void Begin(string key, TimeSpan expiration)
    {
        _expirations.Enqueue(expiration);
        if (Time is { }) _ends[key] = Time.GetUtcNow() + expiration;
    }

    private void End(string key)
    {
        if (Time is { } && _ends.TryGetValue(key, out var end) && end <= Time.GetUtcNow()) _entries.TryRemove(key, out _);
    }
}
