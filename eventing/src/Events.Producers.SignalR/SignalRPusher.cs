using System.ComponentModel;
using System.Text.Json;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

/// <summary>
///     Pushes one event to the clients of one event host, by calling the client's method named after it with the event and its CloudEvents
///     attributes. The code LaunchPad's analyzer writes for the host registers it.
/// </summary>
/// <remarks>
///     The arguments are JSON before SignalR gets them. SignalR writes an argument as the type it finds at run time, and only when it writes to
///     a client, whom it disconnects when that fails; an event is written as the type its host lists, and fails to publish when it can't be.
/// </remarks>
/// <typeparam name="THub">The hub of the event host.</typeparam>
/// <typeparam name="TEvent">The event's type.</typeparam>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class SignalRPusher<THub, TEvent> : IEventPusher<TEvent>
    where THub : Hub
    where TEvent : notnull
{
    private readonly string _name;
    private readonly string _eventHost;
    private readonly IHubContext<THub> _hub;
    private readonly JsonSerializerOptions _json;
    private readonly ILogger _logger;
    private readonly bool _hasBackplane;

    /// <summary>
    ///     Takes what it needs from the application's services.
    /// </summary>
    /// <param name="services">The application's services.</param>
    /// <param name="name">The event's name on the wire.</param>
    public SignalRPusher(IServiceProvider services, string name)
    {
        ArgumentNullException.ThrowIfNull(services);

        _name = name;
        // The generated hub is nested in the event host.
        _eventHost = ( typeof(THub).DeclaringType ?? typeof(THub) ).Name;
        _hub = services.GetRequiredService<IHubContext<THub>>();
        _json = services.GetRequiredService<IOptions<HttpJsonOptions>>().Value.SerializerOptions;
        _logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Rocket.Surgery.LaunchPad.Events.Producers.SignalR");
        _hasBackplane = services.GetRequiredService<HubLifetimeManager<THub>>() is not DefaultHubLifetimeManager<THub>;
    }

    /// <inheritdoc />
    public object EventHost => typeof(THub);

    /// <inheritdoc />
    public async ValueTask PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(published);

        using var activity = SendingInstrumentation.StartSend("signalr", _eventHost, _name, published);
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

    private async ValueTask SendAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        object?[] arguments =
        [
            new EventArgument(JsonSerializer.SerializeToElement(published.Event, _json.GetTypeInfo<TEvent>())),
            new EventArgument(JsonSerializer.SerializeToElement(new(published.Id, _name, published.Time, published.TraceParent), EventsJsonContext.Default.EventAttributes)),
        ];
        if (_hasBackplane)
        {
            // What it waits for is the backplane, which can fail to take the event.
            await _hub.Clients.All.SendCoreAsync(_name, arguments, cancellationToken).ConfigureAwait(false);
            return;
        }

        // SignalR has written to every client that keeps up once this returns, and the task is over when the slowest client has read it: nobody
        // waits for that. SignalR disconnects a client that takes longer than the hub's TransportSendTimeout.
        var sending = _hub.Clients.All.SendCoreAsync(_name, arguments, CancellationToken.None);
        if (!sending.IsCompletedSuccessfully) _ = Log.FailureAsync(sending, _logger, _eventHost, _name);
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
