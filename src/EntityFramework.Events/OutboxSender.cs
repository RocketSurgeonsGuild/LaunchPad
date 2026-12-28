using System.Diagnostics;
using System.Reflection;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Sends the committed events of one DbContext's outbox. Every instance of the application runs one, and the one that holds the outbox's
///     lease sends.
/// </summary>
/// <remarks>
///     <para>
///         A row is deleted once its event is sent, so an event is sent at least once: an instance that dies between the two leaves the row to
///         the next one, which sends it again with the same ID.
///     </para>
///     <para>
///         Only the broker's refusal of an event itself sets that event aside. Whatever else goes wrong says nothing about the event, so its
///         row stays, and the events of that name on that host wait before they are tried again. The others go on.
///     </para>
/// </remarks>
internal sealed partial class OutboxSender<TContext> : BackgroundService
    where TContext : DbContext
{
    private const string PostgreSql = "Npgsql.EntityFrameworkCore.PostgreSQL";
    private static readonly TimeSpan _firstRetryDelay = TimeSpan.FromSeconds(1);

    // How often an instance that doesn't hold the lease asks for it, so it takes over soon after one that stopped, however long the lease is.
    private static readonly TimeSpan _longestStandby = TimeSpan.FromSeconds(5);

    private readonly Dictionary<(string EventHost, string EventName), IEventSender> _senders = [];
    private readonly Dictionary<(string EventHost, string EventName), Delay> _delays = [];
    private readonly List<long> _sent = [];
    private readonly IServiceProvider _services;
    private readonly IServiceScopeFactory _scopes;
    private readonly IEnumerable<OutboxRoute<TContext>> _routes;
    private readonly OutboxOptions _options;
    private readonly OutboxStore<TContext> _store;
    private readonly ILogger _logger;
    private bool _sending;

    public OutboxSender(
        IServiceProvider services,
        IServiceScopeFactory scopes,
        IEnumerable<OutboxRoute<TContext>> routes,
        IOptions<OutboxOptions> options,
        ILogger<OutboxSender<TContext>> logger
    )
    {
        _services = services;
        _scopes = scopes;
        _routes = routes;
        _options = options.Value;
        _store = new(scopes, _options.LeaseDuration);
        _logger = logger;
    }

    // Microsoft.Extensions.ApiDescription.Server starts the application's hosted services when a build writes its OpenAPI documents, where
    // there is no database and no broker, nor the settings of either.
    private static bool WritesDocuments => Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        if (WritesDocuments) return;

        foreach (var route in _routes)
        {
            var sender = route.Sender(_services);
            _senders[(route.EventHost, route.EventName)] = sender;
            if (sender.MaxSendDuration < _options.LeaseDuration) continue;
            throw new InvalidOperationException(
                $"Sending {route.EventName} of {route.EventHost} can take {sender.MaxSendDuration}, but the outbox is leased for {_options.LeaseDuration}: another instance could send at the same time. Raise {nameof(OutboxOptions)}.{nameof(OutboxOptions.LeaseDuration)} or lower the transport's timeout."
            );
        }

        var scope = _scopes.CreateAsyncScope();
        await using (scope.ConfigureAwait(false))
        {
            // A sender on another database could read what isn't committed, or stop the application's writers.
            if (scope.ServiceProvider.GetRequiredService<TContext>().Database.ProviderName is var provider and not PostgreSql)
            {
                throw new NotSupportedException($"The outbox of {typeof(TContext)} needs PostgreSQL ({PostgreSql}), but the context uses {provider}.");
            }
        }

        await base.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failures = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan wait;
            try
            {
                wait = await SendBatchAsync(stoppingToken).ConfigureAwait(false);
                failures = 0;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            // The database can't be reached, or doesn't have the tables yet. The application doesn't stop for it.
            catch (Exception e)
            {
                wait = RetryDelay(++failures);
                LogOutboxFailed(e, typeof(TContext), wait);
            }

            if (wait > TimeSpan.Zero) await Task.Delay(wait, stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        try
        {
            await _store.ReleaseAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            LogReleaseFailed(e, typeof(TContext));
        }
    }

    // Sends the next events, and says how long to wait before the ones after them.
    private async Task<TimeSpan> SendBatchAsync(CancellationToken stoppingToken)
    {
        var holds = await _store.HoldAsync(_options.LeaseDuration / 2, stoppingToken).ConfigureAwait(false);
        if (holds != _sending) LogSending(typeof(TContext), holds ? "sends" : "no longer sends");
        _sending = holds;
        if (!holds) return _options.LeaseDuration / 4 < _longestStandby ? _options.LeaseDuration / 4 : _longestStandby;

        // Sent earlier, when the database could not be told: they must not be read again.
        await DeleteSentAsync(stoppingToken).ConfigureAwait(false);

        var now = Stopwatch.GetTimestamp();
        var messages = await _store.ReadAsync(_options.BatchSize, _delays.Where(delay => delay.Value.Until > now).Select(delay => delay.Key), stoppingToken).ConfigureAwait(false);
        foreach (var route in messages.GroupBy(message => (message.EventHost, message.EventName)))
        {
            if (stoppingToken.IsCancellationRequested) break;
            await SendAsync(route.Key, [.. route]).ConfigureAwait(false);
        }

        return messages.Count == _options.BatchSize ? TimeSpan.Zero : _options.PollingInterval;
    }

    // What is on its way when the application stops is waited for, for MaxSendDuration at most: a cancelled send may have arrived.
    private async Task SendAsync((string EventHost, string EventName) route, OutboxMessage[] messages)
    {
        if (!_senders.TryGetValue(route, out var sender))
        {
            // An instance of a newer version can have published it. This one leaves it for an instance that knows it.
            LogUnknown(route.EventName, route.EventHost, Postpone(route));
            return;
        }

        OutgoingEvent[] events = [.. messages.Select(Outgoing)];
        for (var next = 0; next < events.Length;)
        {
            if (!await _store.RenewAsync(sender.MaxSendDuration, CancellationToken.None).ConfigureAwait(false)) return;
            int sent;
            try
            {
                sent = await sender.SendAsync(events.AsMemory(next).ToArray(), CancellationToken.None).ConfigureAwait(false);
                if (sent < 1 || sent > events.Length - next) throw new InvalidOperationException($"{sender.GetType()} says it sent {sent} of {events.Length - next} events.");
            }
            catch (EventRefusedException e)
            {
                LogRefused(e, route.EventName, events[next].Id, route.EventHost);
                await _store.RefuseAsync(messages[next].Sequence, e.Message, CancellationToken.None).ConfigureAwait(false);
                next++;
                continue;
            }
            catch (Exception e)
            {
                LogNotSent(e, route.EventName, route.EventHost, Postpone(route));
                return;
            }

            _delays.Remove(route);
            _sent.AddRange(messages.Skip(next).Take(sent).Select(message => message.Sequence));
            await DeleteSentAsync(CancellationToken.None).ConfigureAwait(false);
            next += sent;
        }
    }

    private async Task DeleteSentAsync(CancellationToken cancellationToken)
    {
        if (_sent.Count == 0) return;
        await _store.DeleteAsync(_sent, cancellationToken).ConfigureAwait(false);
        _sent.Clear();
    }

    private TimeSpan Postpone((string EventHost, string EventName) route)
    {
        var failures = _delays.TryGetValue(route, out var delay) ? delay.Failures + 1 : 1;
        var wait = RetryDelay(failures);
        _delays[route] = new(failures, Stopwatch.GetTimestamp() + (long)( wait.TotalSeconds * Stopwatch.Frequency ));
        return wait;
    }

    private TimeSpan RetryDelay(int failures)
    {
        // Thirty doublings are far past the longest delay there can be.
        var delay = _firstRetryDelay * Math.Pow(2, Math.Min(failures - 1, 30));
        return delay < _options.MaxRetryDelay ? delay : _options.MaxRetryDelay;
    }

    private static OutgoingEvent Outgoing(OutboxMessage message) =>
        new()
        {
            Id = message.EventId,
            Name = message.EventName,
            Time = message.Time,
            TraceParent = message.TraceParent,
            TraceState = message.TraceState,
            Content = message.Content,
        };

    [LoggerMessage(LogLevel.Information, "This instance {Sends} the outbox of {DbContext}")]
    private partial void LogSending(Type dbContext, string sends);

    [LoggerMessage(LogLevel.Warning, "{EventName} of {EventHost} could not be sent; its events stay in the outbox and are tried again in {Delay}")]
    private partial void LogNotSent(Exception exception, string eventName, string eventHost, TimeSpan delay);

    [LoggerMessage(LogLevel.Error, "{EventName} ({EventId}) of {EventHost} was refused and is not sent again; it stays in the outbox with the reason")]
    private partial void LogRefused(Exception exception, string eventName, string eventId, string eventHost);

    [LoggerMessage(LogLevel.Warning, "The outbox has {EventName} of {EventHost}, which this instance has no event host for; it looks again in {Delay}")]
    private partial void LogUnknown(string eventName, string eventHost, TimeSpan delay);

    [LoggerMessage(LogLevel.Error, "The outbox of {DbContext} could not be read or written; it is tried again in {Delay}")]
    private partial void LogOutboxFailed(Exception exception, Type dbContext, TimeSpan delay);

    [LoggerMessage(LogLevel.Warning, "The lease on the outbox of {DbContext} could not be given up; another instance takes over when it ends")]
    private partial void LogReleaseFailed(Exception exception, Type dbContext);

    private readonly record struct Delay(int Failures, long Until);
}
