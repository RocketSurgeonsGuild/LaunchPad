using System.ComponentModel;

namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

/// <summary>
///     Pushes one event to the clients of one event host. The code LaunchPad's analyzer writes for the host registers it.
/// </summary>
/// <typeparam name="TClients">The clients of the event host.</typeparam>
/// <typeparam name="TEvent">The event's type.</typeparam>
/// <param name="clients">The clients of the event host.</param>
/// <param name="name">The event's name on the wire.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class ServerSentEventsPusher<TClients, TEvent>(TClients clients, string name) : IEventPusher<TEvent>
    where TClients : ServerSentEventsClients
    where TEvent : notnull
{
    /// <inheritdoc />
    public object EventHost => clients;

    /// <inheritdoc />
    public ValueTask PushAsync(PublishedEvent<TEvent> published, CancellationToken cancellationToken) => clients.PushAsync(name, published, cancellationToken);
}
