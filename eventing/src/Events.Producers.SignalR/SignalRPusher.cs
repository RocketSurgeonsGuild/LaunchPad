using System.ComponentModel;
using System.Text.Json;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     Pushes the events of one event host to its clients, by calling the client's method named after the event with the event and its CloudEvents
///     attributes. The code LaunchPad's analyzer writes for the host registers it.
/// </summary>
/// <remarks>
///     The arguments are JSON before SignalR gets them. SignalR writes an argument as the type it finds at run time, and only when it writes to
///     a client, whom it disconnects when that fails; an event is written as the type its host lists, and the push fails when it can't be.
/// </remarks>
/// <typeparam name="THub">The hub of the event host.</typeparam>
/// <param name="hub">The hub.</param>
/// <param name="lifetime">What sends to the hub's clients: SignalR itself, or a backplane.</param>
/// <param name="json">The application's JSON options, which an event is written with.</param>
/// <param name="logger">The logger.</param>
/// <param name="host">The event host.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class SignalRPusher<THub>(
    IHubContext<THub> hub,
    HubLifetimeManager<THub> lifetime,
    IOptions<HttpJsonOptions> json,
    ILogger<SignalRPusher<THub>> logger,
    EventHostMetadata host
) : IEventPushTransport
    where THub : Hub
{
    private readonly JsonSerializerOptions _json = json.Value.SerializerOptions;
    private readonly bool _hasBackplane = lifetime is not DefaultHubLifetimeManager<THub>;

    /// <inheritdoc />
    public bool CanPush<TEvent>()
        where TEvent : IEvent => host.Sends<TEvent>();

    /// <inheritdoc />
    public async ValueTask PushAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent
    {
        ArgumentNullException.ThrowIfNull(published);

        using var activity = SendingInstrumentation.StartSend("signalr", host.Name, TEvent.EventName, published);
        try
        {
            await SendAsync(published, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e)
        {
            EventsInstrumentation.Fail(activity, e);
            throw;
        }
    }

    private async ValueTask SendAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent
    {
        cancellationToken.ThrowIfCancellationRequested();
        object?[] arguments =
        [
            new EventArgument(JsonSerializer.SerializeToElement(published.Event, _json.GetTypeInfo<TEvent>())),
            new EventArgument(JsonSerializer.SerializeToElement(new(published.Id, TEvent.EventName, published.Time, published.TraceParent), EventsJsonContext.Default.EventAttributes)),
        ];
        if (_hasBackplane)
        {
            // What it waits for is the backplane, which can fail to take the event.
            await hub.Clients.All.SendCoreAsync(TEvent.EventName, arguments, cancellationToken).ConfigureAwait(false);
            return;
        }

        // SignalR has written to every client that keeps up once this returns, and the task is over when the slowest client has read it: nobody
        // waits for that. SignalR disconnects a client that takes longer than the hub's TransportSendTimeout.
        var sending = hub.Clients.All.SendCoreAsync(TEvent.EventName, arguments, CancellationToken.None);
        if (!sending.IsCompletedSuccessfully) _ = Log.FailureAsync(sending, logger, host.Name, TEvent.EventName);
    }
}

internal static partial class Log
{
    public static async Task FailureAsync(Task sending, ILogger logger, string eventHost, string eventName)
    {
        try
        {
            await sending.ConfigureAwait(false);
        }
        catch (Exception e)
        {
            NotSent(logger, e, eventName, eventHost);
        }
    }

    [LoggerMessage(LogLevel.Warning, "{EventName} could not be sent to every client of {EventHost}")]
    private static partial void NotSent(ILogger logger, Exception exception, string eventName, string eventHost);
}
