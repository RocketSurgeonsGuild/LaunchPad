using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Sends the committed events of one outbox while it holds the outbox's lease.
/// </summary>
/// <remarks>
///     Only the broker's refusal of an event itself sets that event aside. Whatever else goes wrong says nothing about the event, so its message
///     stays, and the events of that name on that host wait before they are tried again. The others go on.
/// </remarks>
internal sealed partial class OutboxSender(
    string outbox,
    IOutboxStore store,
    IServiceProvider services,
    IEnumerable<OutboxRegistration> registrations,
    OutboxOptions options,
    TimeProvider timeProvider,
    ILogger<OutboxSender> logger
) : IOutboxSender, IDisposable
{
    // How often an instance that doesn't hold the lease asks for it, so it takes over soon after one that stopped, however long the lease is.
    private static readonly TimeSpan _longestStandby = TimeSpan.FromSeconds(5);

    // How often the sending instance looks for refused events that are too old, and how many it deletes in one transaction.
    private static readonly TimeSpan _cleaningInterval = TimeSpan.FromHours(1);
    private const int CleaningBatchSize = 100;

    // The background service and a timer of the same application share this sender, and so its lease.
    private readonly SemaphoreSlim _turn = new(1, 1);
    private readonly Dictionary<OutboxRoute, IEventSender> _senders = [];
    private readonly Dictionary<OutboxRoute, Delay> _delays = [];
    private readonly List<OutboxMessage> _sent = [];
    private readonly HeldLease _lease = new(store, options.LeaseDuration, timeProvider);
    private long? _cleaned;
    private int _deleted;
    private bool _verified;
    private bool _sending;
    private bool _tooLate;

    public string Outbox => outbox;

    private TimeSpan Standby => options.LeaseDuration / 4 < _longestStandby ? options.LeaseDuration / 4 : _longestStandby;

    public Task VerifyAsync(CancellationToken cancellationToken) => InTurnAsync(VerifyOnceAsync, cancellationToken);

    public async Task<TimeSpan> SendBatchAsync(CancellationToken cancellationToken)
    {
        var wait = TimeSpan.Zero;
        await InTurnAsync(async token => wait = await SendNextAsync(token).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
        return wait;
    }

    public Task SendAllAsync(CancellationToken cancellationToken) =>
        InTurnAsync(
            async token =>
            {
                // A slow database is worth a word for each run, as nothing is sent then.
                _tooLate = false;
                try
                {
                    while (await SendNextAsync(token).ConfigureAwait(false) == TimeSpan.Zero) token.ThrowIfCancellationRequested();
                    // Or it looks like a run that had nothing to send. Without the lease it is another's to say. Another may also have sent it since
                    // this one tried.
                    if (_sending && _delays.Count > 0 && ( await store.ReadAsync(1, [], token).ConfigureAwait(false) ).Count > 0) LogNotAllSent(outbox, string.Join(", ", _delays.Keys.Select(route => $"{route.EventName} of {route.EventHost}")));
                }
                finally
                {
                    await GiveUpLeaseAsync().ConfigureAwait(false);
                }
            },
            cancellationToken
        );

    public Task ReleaseAsync() => InTurnAsync(_ => GiveUpLeaseAsync(), CancellationToken.None);

    public void Dispose() => _turn.Dispose();

    private async Task InTurnAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await action(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _turn.Release();
        }
    }

    private async Task VerifyOnceAsync(CancellationToken cancellationToken)
    {
        if (_verified) return;

        foreach (var (_, route, create) in registrations.Where(registration => registration.Outbox == outbox))
        {
            if (!_senders.TryGetValue(route, out var sender)) _senders.Add(route, sender = create(services));
            if (sender.MaxSendDuration < options.LeaseDuration) continue;
            throw new InvalidOperationException(
                $"Sending {route.EventName} of {route.EventHost} can take {sender.MaxSendDuration}, but the outbox is leased for {options.LeaseDuration}: another instance could send at the same time. Raise {nameof(OutboxOptions)}.{nameof(OutboxOptions.LeaseDuration)} or lower the transport's timeout."
            );
        }

        await store.VerifyAsync(cancellationToken).ConfigureAwait(false);
        _verified = true;
    }

    private async Task GiveUpLeaseAsync()
    {
        var isInDoubt = _lease.IsInDoubt;
        try
        {
            await _lease.ReleaseAsync(CancellationToken.None).ConfigureAwait(false);
        }
        // An application that stops while the database doesn't answer has most likely not got it.
        catch (Exception e) when (isInDoubt)
        {
            LogReleaseInDoubt(e, outbox);
        }
        catch (Exception e)
        {
            LogReleaseFailed(e, outbox);
        }
    }

    private async Task<TimeSpan> SendNextAsync(CancellationToken cancellationToken)
    {
        await VerifyOnceAsync(cancellationToken).ConfigureAwait(false);
        var holds = await CanSendAsync(await _lease.HoldAsync(options.LeaseDuration / 2, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
        if (holds != _sending) LogSending(outbox, holds ? "sends" : "no longer sends");
        _sending = holds;
        if (!holds) return Standby;

        // Sent earlier, when the database could not be told: they must not be read again.
        await DeleteSentAsync(cancellationToken).ConfigureAwait(false);

        OutboxRoute[] waiting = [.. _delays.Where(delay => timeProvider.GetElapsedTime(delay.Value.Since) < delay.Value.Wait).Select(delay => delay.Key)];
        var messages = await store.ReadAsync(options.BatchSize, waiting, cancellationToken).ConfigureAwait(false);
        var routes = messages.ToLookup(message => new OutboxRoute(message.EventHost, message.EventName));
        // Another instance has sent what this one could not.
        if (messages.Count < options.BatchSize) foreach (var route in _delays.Keys.Except(waiting).Where(route => !routes.Contains(route)).ToArray()) _delays.Remove(route);
        foreach (var route in routes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!await SendAsync(route.Key, [.. route], cancellationToken).ConfigureAwait(false)) return Standby;
        }

        var isClean = await CleanAsync(cancellationToken).ConfigureAwait(false);
        return messages.Count >= options.BatchSize || !isClean ? TimeSpan.Zero : options.PollingInterval;
    }

    // Nothing depends on it, so it never keeps events from being sent: one batch, and then what waits comes first again. Returns whether there
    // is no other.
    private async Task<bool> CleanAsync(CancellationToken cancellationToken)
    {
        if (options.RefusedRetention is not { } retention || ( _cleaned is { } last && timeProvider.GetElapsedTime(last) < _cleaningInterval )) return true;
        try
        {
            var batch = await store.DeleteRefusedAsync(retention, CleaningBatchSize, cancellationToken).ConfigureAwait(false);
            _deleted += batch;
            if (batch >= CleaningBatchSize) return false;
        }
        catch (Exception e) when (!cancellationToken.IsCancellationRequested)
        {
            LogNotCleaned(e, outbox, _cleaningInterval);
        }

        _cleaned = timeProvider.GetTimestamp();
        if (_deleted > 0) LogCleaned(_deleted, outbox, retention);
        _deleted = 0;
        return true;
    }

    // An instance that gets the lease but too late to use it would go on renewing it, and keep a faster one from sending. So it gives it up.
    private async Task<bool> CanSendAsync(LeaseAnswer answer)
    {
        if (answer != LeaseAnswer.TooLate) return answer == LeaseAnswer.Held;
        // Once, until it has sent again: it tries again every few seconds.
        if (!_tooLate) LogTooLate(outbox, options.LeaseDuration);
        _tooLate = true;
        await GiveUpLeaseAsync().ConfigureAwait(false);
        return false;
    }

    // Returns whether this instance still has the lease for the events of another route. What is on its way when the application stops is waited
    // for, for MaxSendDuration at most: a cancelled send may have arrived. No other is begun then.
    private async Task<bool> SendAsync(OutboxRoute route, OutboxMessage[] messages, CancellationToken cancellationToken)
    {
        if (!_senders.TryGetValue(route, out var sender))
        {
            // An instance of a newer version can have published it. This one leaves it for an instance that knows it.
            LogUnknown(route.EventName, route.EventHost, Postpone(route));
            await FailAsync(messages[0], null).ConfigureAwait(false);
            return true;
        }

        OutgoingEvent[] events = [.. messages.Select(Outgoing)];
        for (var next = 0; next < events.Length;)
        {
            if (!await CanSendAsync(await _lease.RenewAsync(sender.MaxSendDuration, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false)) return false;
            // After the lease, as the database can take its time to answer.
            cancellationToken.ThrowIfCancellationRequested();
            int sent;
            try
            {
                sent = await sender.SendAsync(events.AsMemory(next).ToArray(), CancellationToken.None).ConfigureAwait(false);
                if (sent < 1 || sent > events.Length - next) throw new InvalidOperationException($"{sender.GetType()} says it sent {sent} of {events.Length - next} events.");
            }
            catch (EventRefusedException e)
            {
                LogRefused(e, route.EventName, events[next].Id, route.EventHost);
                await store.RefuseAsync(messages[next], e.Message, CancellationToken.None).ConfigureAwait(false);
                // Not before, as the broker is asked again if the outbox can't be told.
                SendingInstrumentation.RecordRefusal(route);
                next++;
                continue;
            }
            catch (Exception e)
            {
                LogNotSent(e, route.EventName, route.EventHost, Postpone(route));
                await FailAsync(messages[next], e).ConfigureAwait(false);
                return true;
            }

            _tooLate = false;
            _delays.Remove(route);
            _sent.AddRange(messages.Skip(next).Take(sent));
            await DeleteSentAsync(CancellationToken.None).ConfigureAwait(false);
            next += sent;
        }

        return true;
    }

    // The events behind it wait for this one, so it is the one to look at, whether it is the reason or not.
    private async Task FailAsync(OutboxMessage message, Exception? exception)
    {
        var attempts = message.Attempts + 1;
        var age = timeProvider.GetUtcNow() - Published(message);
        var isReported = message.ReportedAt is null && ( attempts >= options.ReportAttempts || age >= options.ReportAge );
        // Before the outbox knows of it, as one entry too many is better than none.
        if (isReported) LogStuck(exception, message.EventName, message.EventId, message.EventHost, attempts, age);
        await store.FailAsync(message, isReported, CancellationToken.None).ConfigureAwait(false);
    }

    private async Task DeleteSentAsync(CancellationToken cancellationToken)
    {
        if (_sent.Count == 0) return;
        await store.DeleteAsync(_sent, cancellationToken).ConfigureAwait(false);
        _sent.Clear();
    }

    private TimeSpan Postpone(OutboxRoute route)
    {
        var failures = _delays.TryGetValue(route, out var delay) ? delay.Failures + 1 : 1;
        var wait = options.RetryDelay(failures);
        _delays[route] = new(failures, timeProvider.GetTimestamp(), wait);
        return wait;
    }

    // A store can leave out that it is UTC, and then it would be taken for local time.
    private static DateTimeOffset Published(OutboxMessage message) => new(DateTime.SpecifyKind(message.Time, DateTimeKind.Utc));

    private static OutgoingEvent Outgoing(OutboxMessage message) =>
        new()
        {
            Id = message.EventId,
            Name = message.EventName,
            Time = Published(message),
            TraceParent = message.TraceParent,
            TraceState = message.TraceState,
            Content = message.Content,
        };

    [LoggerMessage(LogLevel.Information, "This instance {Sends} the outbox of {Outbox}")]
    private partial void LogSending(string outbox, string sends);

    [LoggerMessage(
        LogLevel.Warning,
        "The database answers so slowly that the lease on the outbox of {Outbox}, which lasts {LeaseDuration}, is used up before this instance can send with it. It gives the lease up and keeps trying; raise OutboxOptions.LeaseDuration if this goes on"
    )]
    private partial void LogTooLate(string outbox, TimeSpan leaseDuration);

    [LoggerMessage(LogLevel.Warning, "{EventName} of {EventHost} could not be sent; its events stay in the outbox and are tried again in {Delay}")]
    private partial void LogNotSent(Exception exception, string eventName, string eventHost, TimeSpan delay);

    [LoggerMessage(
        LogLevel.Error,
        "{EventName} ({CloudEventId}) of {EventHost} can't be sent: it failed {Attempts} times and was published {Age} ago. It stays in the outbox and is tried again, and the later events of its name wait for it. This is logged once"
    )]
    private partial void LogStuck(Exception? exception, string eventName, string cloudEventId, string eventHost, int attempts, TimeSpan age);

    [LoggerMessage(LogLevel.Warning, "The outbox of {Outbox} still has events that could not be sent, and are tried again: {Events}")]
    private partial void LogNotAllSent(string outbox, string events);

    [LoggerMessage(LogLevel.Information, "Deleted {Count} events from the outbox of {Outbox} that were refused more than {Retention} ago")]
    private partial void LogCleaned(int count, string outbox, TimeSpan retention);

    [LoggerMessage(LogLevel.Warning, "The old refused events in the outbox of {Outbox} could not be deleted; it is tried again in {Interval}")]
    private partial void LogNotCleaned(Exception exception, string outbox, TimeSpan interval);

    [LoggerMessage(LogLevel.Error, "{EventName} ({CloudEventId}) of {EventHost} was refused and is not sent again by itself; it stays in the outbox with the reason, and IRefusedEvents can send it again")]
    private partial void LogRefused(Exception exception, string eventName, string cloudEventId, string eventHost);

    [LoggerMessage(LogLevel.Warning, "The outbox has {EventName} of {EventHost}, which this instance has no event host for; it looks again in {Delay}")]
    private partial void LogUnknown(string eventName, string eventHost, TimeSpan delay);

    [LoggerMessage(LogLevel.Warning, "The lease on the outbox of {Outbox} could not be given up; another instance takes over when it ends")]
    private partial void LogReleaseFailed(Exception exception, string outbox);

    [LoggerMessage(LogLevel.Information, "The database didn't say whether this instance has the lease on the outbox of {Outbox}, and it could not be given up; if it has, another instance takes over when it ends")]
    private partial void LogReleaseInDoubt(Exception exception, string outbox);

    private readonly record struct Delay(int Failures, long Since, TimeSpan Wait);
}
