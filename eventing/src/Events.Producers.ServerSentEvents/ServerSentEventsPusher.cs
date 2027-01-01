using System.ComponentModel;

namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

/// <summary>
///     Pushes the events of one event host to its clients. The code LaunchPad's analyzer writes for the host registers it.
/// </summary>
/// <typeparam name="TClients">The clients of the event host.</typeparam>
/// <param name="clients">The clients of the event host.</param>
/// <param name="host">The event host.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ServerSentEventsPusher<TClients>(TClients clients, EventHostMetadata host) : IEventPushTransport
    where TClients : ServerSentEventsClients
{
    /// <inheritdoc />
    public bool CanPush<TEvent>()
        where TEvent : IEvent => host.Sends<TEvent>();

    /// <inheritdoc />
    public ValueTask PushAsync<TEvent>(PublishedEvent<TEvent> published, CancellationToken cancellationToken)
        where TEvent : IEvent => clients.PushAsync(TEvent.EventName, published, cancellationToken);
}
