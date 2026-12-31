using System.Buffers;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Net.ServerSentEvents;
using System.Text.Json;
using System.Threading.Channels;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

/// <summary>
///     The clients connected to one event host over server-sent events. The code LaunchPad's analyzer writes for the host derives a class of its
///     own from it, which is a singleton.
/// </summary>
/// <remarks>
///     An event is written once and queued for each client, so publishing never waits for a client. A client whose queue is full is disconnected
///     rather than left to miss an event it can't know about.
/// </remarks>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract partial class ServerSentEventsClients
{
    private static readonly byte[] _connected = ": connected\n\n"u8.ToArray();
    private static readonly byte[] _keepAlive = ": keep-alive\n\n"u8.ToArray();

    // The longest a timer takes, about 49 days. A client that is still there then connects again.
    private static readonly TimeSpan _longestTimer = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    private readonly ConcurrentDictionary<Client, byte> _clients = new();
    private readonly ServerSentEventsOptions _options;
    private readonly ConnectionLimits _limits;
    private readonly JsonSerializerOptions _json;
    private readonly CancellationToken _stopping;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;
    private readonly Type _eventHost;

    /// <summary>
    ///     Takes what it needs from the application's services.
    /// </summary>
    /// <param name="services">The application's services.</param>
    protected ServerSentEventsClients(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        _options = services.GetRequiredService<IOptions<ServerSentEventsOptions>>().Value;
        _limits = services.GetRequiredService<ConnectionLimits>();
        _json = services.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        _stopping = services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        _timeProvider = services.GetRequiredService<TimeProvider>();
        _logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents");
        // The generated class is nested in the event host.
        _eventHost = GetType().DeclaringType ?? GetType();
    }

    /// <summary>
    ///     How many clients are connected.
    /// </summary>
    public int Count => _clients.Count;

    /// <summary>
    ///     Sends the host's events to a client until it leaves, its token expires, it falls behind or the application stops. One that is over a
    ///     limit is refused.
    /// </summary>
    /// <param name="context">The client's request.</param>
    /// <returns>A task that completes when the client is gone.</returns>
    public async Task ConnectAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var expiresAt = await ExpiresAtAsync(context).ConfigureAwait(false);
        var expiresIn = expiresAt - _timeProvider.GetUtcNow();
        if (expiresIn <= TimeSpan.Zero)
        {
            await EventConnection.ChallengeAsync(context).ConfigureAwait(false);
            return;
        }

        using var slot = _limits.Take(context.User, _eventHost.FullName!, out var refusal);
        if (slot is null)
        {
            LogRefused(_eventHost, refusal!.Value);
            await EventConnection.RefuseAsync(context, refusal.Value).ConfigureAwait(false);
            return;
        }

        using var expiration = expiresIn is { } delay ? new CancellationTokenSource(delay < _longestTimer ? delay : _longestTimer, _timeProvider) : null;
        using var client = new Client(_options.ClientBufferCapacity, context.RequestAborted, _stopping, expiration?.Token ?? CancellationToken.None);
        // Before the response starts: a client that has seen it start gets every event published from then on.
        _clients.TryAdd(client, 0);
        LogConnected(_eventHost, Count);
        try
        {
            await SendAsync(context, client, expiresAt).ConfigureAwait(false);
            LogExpired(_eventHost);
        }
        catch (OperationCanceledException) when (client.Token.IsCancellationRequested)
        {
            if (expiration is { IsCancellationRequested: true }) LogExpired(_eventHost);
        }
        catch (IOException) { }
        finally
        {
            _clients.TryRemove(client, out _);
            LogDisconnected(_eventHost, Count);
            // Not a proper end of the response, so the client knows to connect again.
            if (client.IsTooSlow) context.Abort();
        }
    }

    // A host for everyone lets the client in again without a sign-in, so it doesn't matter there whether it has expired.
    private async ValueTask<DateTimeOffset?> ExpiresAtAsync(HttpContext context) =>
        _options.CloseOnAuthenticationExpiration && context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is null ? await EventConnection.ExpiresAtAsync(context).ConfigureAwait(false) : null;

    internal async ValueTask PushAsync<TEvent>(string name, PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        // A client can't be sent the trace: the format has no place for it, and a browser would not show it.
        using var activity = SendingInstrumentation.StartSend("server_sent_events", _eventHost.Name, name, published);
        activity?.SetTag("launchpad.event.clients", Count);
        try
        {
            await QueueAsync(name, published, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            EventsInstrumentation.Fail(activity, e);
            throw;
        }
    }

    private async ValueTask QueueAsync<TEvent>(string name, PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : notnull
    {
        // Before looking for clients, so an event no JSON context declares fails whether or not one is connected.
        var type = _json.GetTypeInfo<TEvent>();
        if (_clients.IsEmpty) return;

        var frame = await FrameAsync(new SseItem<byte[]>(JsonSerializer.SerializeToUtf8Bytes(published.Event, type), name) { EventId = published.Id }, cancellationToken).ConfigureAwait(false);
        foreach (var (client, _) in _clients)
        {
            if (client.Frames.Writer.TryWrite(frame) || !client.Disconnect()) continue;
            LogTooSlow(_eventHost, _options.ClientBufferCapacity);
        }
    }

    // The event as it goes over the wire, the same bytes for every client.
    private static async ValueTask<ReadOnlyMemory<byte>> FrameAsync(SseItem<byte[]> item, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        await SseFormatter.WriteAsync(Single(item), stream, static (item, writer) => writer.Write(item.Data), cancellationToken).ConfigureAwait(false);
        return stream.ToArray();

        static async IAsyncEnumerable<SseItem<byte[]>> Single(SseItem<byte[]> item)
        {
            await Task.CompletedTask.ConfigureAwait(false);
            yield return item;
        }
    }

    // Returns when the client's sign-in has expired by the clock. Its timer mostly ends the stream first, but doesn't notice when the clock is put
    // forward, or that the machine was asleep.
    private async Task SendAsync(HttpContext context, Client client, DateTimeOffset? expiresAt)
    {
        var cancellationToken = client.Token;
        var response = context.Response;
        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-cache,no-store";
        response.Headers.Pragma = "no-cache";
        // As ASP.NET Core's own server-sent events result does, so that nothing compresses the stream and holds events back; and for nginx.
        response.Headers.ContentEncoding = "identity";
        response.Headers["X-Accel-Buffering"] = "no";
        context.Features.GetRequiredFeature<IHttpResponseBodyFeature>().DisableBuffering();

        // The headers go out with the first bytes, so without a comment the client would not know it is connected until the first event.
        await response.Body.WriteAsync(_connected, cancellationToken).ConfigureAwait(false);
        await response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);

        using var timer = new PeriodicTimer(_options.KeepAliveInterval, _timeProvider);
        var frames = client.Frames.Reader;
        var ready = frames.WaitToReadAsync(cancellationToken).AsTask();
        var tick = timer.WaitForNextTickAsync(cancellationToken).AsTask();
        while (true)
        {
            var next = await Task.WhenAny(ready, tick).ConfigureAwait(false);
            if (expiresAt <= _timeProvider.GetUtcNow()) return;
            if (next == ready)
            {
                await ready.ConfigureAwait(false);
                while (frames.TryRead(out var frame)) await response.Body.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
                ready = frames.WaitToReadAsync(cancellationToken).AsTask();
            }
            else
            {
                await tick.ConfigureAwait(false);
                await response.Body.WriteAsync(_keepAlive, cancellationToken).ConfigureAwait(false);
                tick = timer.WaitForNextTickAsync(cancellationToken).AsTask();
            }

            await response.Body.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    [LoggerMessage(LogLevel.Debug, "A client connected to {EventHost}; {Count} are connected")]
    private partial void LogConnected(Type eventHost, int count);

    [LoggerMessage(LogLevel.Debug, "A client of {EventHost} disconnected; {Count} are connected")]
    private partial void LogDisconnected(Type eventHost, int count);

    [LoggerMessage(LogLevel.Debug, "A client of {EventHost} is refused, as there are as many connections as the limit of one {Limit} allows")]
    private partial void LogRefused(Type eventHost, ConnectionRefusal limit);

    [LoggerMessage(LogLevel.Debug, "A client of {EventHost} is disconnected, as its sign-in has expired")]
    private partial void LogExpired(Type eventHost);

    [LoggerMessage(LogLevel.Warning, "A client of {EventHost} has {Capacity} events waiting and can't keep up, so it is disconnected")]
    private partial void LogTooSlow(Type eventHost, int capacity);

    private sealed class Client(int capacity, CancellationToken aborted, CancellationToken stopping, CancellationToken expired) : IDisposable
    {
        private readonly CancellationTokenSource _source = CancellationTokenSource.CreateLinkedTokenSource(aborted, stopping, expired);
        private int _tooSlow;

        public Channel<ReadOnlyMemory<byte>> Frames { get; } = Channel.CreateBounded<ReadOnlyMemory<byte>>(new BoundedChannelOptions(capacity) { SingleReader = true });

        public CancellationToken Token => _source.Token;

        public bool IsTooSlow => Volatile.Read(ref _tooSlow) == 1;

        /// <summary>Ends the client's stream; false when that was done already.</summary>
        public bool Disconnect()
        {
            if (Interlocked.Exchange(ref _tooSlow, 1) == 1) return false;
            try
            {
                // Asynchronously: the publisher must not run what is waiting on the client's token.
                _ = _source.CancelAsync();
            }
            catch (ObjectDisposedException)
            {
                // The client left at the same time.
            }

            return true;
        }

        public void Dispose() => _source.Dispose();
    }
}
