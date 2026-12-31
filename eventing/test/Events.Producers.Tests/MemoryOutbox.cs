using System.Collections.Concurrent;
using System.Text;

using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Events;

namespace Events.Producers.Tests;

/// <summary>An outbox in memory, whose lease ends by its clock as in a database, and which fails when a test says so.</summary>
internal sealed class MemoryOutbox(TimeProvider? clock = null) : IOutboxStore
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly Lock _lock = new();
    private readonly List<OutboxMessage> _messages = [];
    private DateTimeOffset _expires;
    private long _sequence;

    public Guid? Holder { get; private set; }

    /// <summary>What happens before the outbox answers any question.</summary>
    public Func<string, CancellationToken, Task> Before { get; set; } = (_, _) => Task.CompletedTask;

    public int LeasesTaken { get; private set; }

    public IReadOnlyList<OutboxMessage> Messages
    {
        get
        {
            lock (_lock) return [.. _messages];
        }
    }

    public IEnumerable<string> Waiting => Messages.Where(message => message.RefusedAt is null).Select(message => Encoding.UTF8.GetString(message.Content));

    public void Add(string name, params IEnumerable<string> contents)
    {
        lock (_lock)
        {
            foreach (var content in contents)
            {
                _messages.Add(
                    new()
                    {
                        Sequence = ++_sequence,
                        EventId = $"{Guid.NewGuid()}",
                        EventHost = OutboxHost.EventHost,
                        EventName = name,
                        Time = _clock.GetUtcNow().UtcDateTime,
                        Content = Encoding.UTF8.GetBytes(content),
                    }
                );
            }
        }
    }

    /// <summary>The lease ends, and another instance takes it.</summary>
    public void GiveLeaseToAnother()
    {
        lock (_lock) (Holder, _expires) = (Guid.NewGuid(), DateTimeOffset.MaxValue);
    }

    public Task VerifyAsync(CancellationToken cancellationToken) => Before(nameof(VerifyAsync), cancellationToken);

    public async Task<bool> TakeLeaseAsync(Guid holder, TimeSpan duration, CancellationToken cancellationToken)
    {
        await Before(nameof(TakeLeaseAsync), cancellationToken);
        lock (_lock)
        {
            if (Holder is { } other && other != holder && _expires > _clock.GetUtcNow()) return false;
            (Holder, _expires) = (holder, _clock.GetUtcNow() + duration);
            LeasesTaken++;
            return true;
        }
    }

    public async Task ReleaseLeaseAsync(Guid holder, CancellationToken cancellationToken)
    {
        await Before(nameof(ReleaseLeaseAsync), cancellationToken);
        lock (_lock)
        {
            if (Holder == holder) Holder = null;
        }
    }

    public async Task<IReadOnlyList<OutboxMessage>> ReadAsync(int count, IReadOnlyCollection<OutboxRoute> except, CancellationToken cancellationToken)
    {
        await Before(nameof(ReadAsync), cancellationToken);
        return [.. Messages.Where(message => message.RefusedAt is null && !except.Contains(new(message.EventHost, message.EventName))).Take(count)];
    }

    public async Task DeleteAsync(IReadOnlyCollection<OutboxMessage> messages, CancellationToken cancellationToken)
    {
        await Before(nameof(DeleteAsync), cancellationToken);
        lock (_lock) _messages.RemoveAll(messages.Contains);
    }

    public async Task RefuseAsync(OutboxMessage message, string reason, CancellationToken cancellationToken)
    {
        await Before(nameof(RefuseAsync), cancellationToken);
        Replace(message, With(message, message.Attempts, message.ReportedAt, _clock.GetUtcNow().UtcDateTime, reason));
    }

    public async Task FailAsync(OutboxMessage message, bool isReported, CancellationToken cancellationToken)
    {
        await Before(nameof(FailAsync), cancellationToken);
        Replace(message, With(message, message.Attempts + 1, isReported ? _clock.GetUtcNow().UtcDateTime : message.ReportedAt, null, null));
    }

    public async Task<IReadOnlyList<OutboxMessage>> ReadRefusedAsync(int count, OutboxMessage? after, CancellationToken cancellationToken)
    {
        await Before(nameof(ReadRefusedAsync), cancellationToken);
        return [.. Refused.SkipWhile(message => after is { } && (message.RefusedAt, message.Sequence).CompareTo((after.RefusedAt, after.Sequence)) <= 0).Take(count)];
    }

    public async Task<int> ResendRefusedAsync(string? eventId, CancellationToken cancellationToken)
    {
        await Before(nameof(ResendRefusedAsync), cancellationToken);
        OutboxMessage[] refused = [.. Refused.Where(message => eventId is null || message.EventId == eventId)];
        foreach (var message in refused) Replace(message, With(message, 0, null, null, null));
        return refused.Length;
    }

    public async Task<int> DeleteRefusedAsync(TimeSpan retention, int count, CancellationToken cancellationToken)
    {
        await Before(nameof(DeleteRefusedAsync), cancellationToken);
        var before = _clock.GetUtcNow().UtcDateTime - retention;
        OutboxMessage[] old = [.. Refused.Where(message => message.RefusedAt < before).Take(count)];
        lock (_lock) _messages.RemoveAll(old.Contains);
        return old.Length;
    }

    public async Task<OutboxBacklog> MeasureAsync(int most, CancellationToken cancellationToken)
    {
        await Before(nameof(MeasureAsync), cancellationToken);
        OutboxMessage[] waiting = [.. Messages.Where(message => message.RefusedAt is null)];
        return new(Math.Min(waiting.Length, most), waiting.FirstOrDefault()?.Time, Math.Min(Refused.Count(), most));
    }

    private IEnumerable<OutboxMessage> Refused => Messages.Where(message => message.RefusedAt is { }).OrderBy(message => message.RefusedAt).ThenBy(message => message.Sequence);

    private void Replace(OutboxMessage message, OutboxMessage by)
    {
        lock (_lock) _messages[_messages.IndexOf(message)] = by;
    }

    private static OutboxMessage With(OutboxMessage message, int attempts, DateTime? reportedAt, DateTime? refusedAt, string? reason) =>
        new()
        {
            Sequence = message.Sequence,
            EventId = message.EventId,
            EventHost = message.EventHost,
            EventName = message.EventName,
            Time = message.Time,
            Content = message.Content,
            Attempts = attempts,
            ReportedAt = reportedAt,
            RefusedAt = refusedAt,
            RefusedReason = reason,
        };
}

/// <summary>A broker in memory, which does what a test says before it takes the events.</summary>
internal sealed class MemoryBroker(Func<IReadOnlyList<string>, ValueTask<int>>? send = null) : IEventSender
{
    public ConcurrentQueue<string> Sent { get; } = [];

    public TimeSpan MaxSendDuration { get; init; } = TimeSpan.FromMilliseconds(500);

    public async ValueTask<int> SendAsync(IReadOnlyList<OutgoingEvent> events, CancellationToken cancellationToken)
    {
        string[] contents = [.. events.Select(e => Encoding.UTF8.GetString(e.Content.Span))];
        var count = send is null ? contents.Length : await send(contents);
        foreach (var content in contents.Take(count)) Sent.Enqueue(content);
        return count;
    }
}

/// <summary>What the loggers of a test's services wrote.</summary>
internal sealed class MemoryLogs : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<(LogLevel Level, string Message)> _entries = [];

    public IEnumerable<string> Of(LogLevel level) => _entries.Where(entry => entry.Level == level).Select(entry => entry.Message);

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        _entries.Enqueue((logLevel, formatter(state, exception)));

    public void Dispose() { }
}
