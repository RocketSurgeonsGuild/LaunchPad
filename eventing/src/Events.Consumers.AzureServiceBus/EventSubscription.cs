using System.ComponentModel;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

/// <summary>
///     A subscription an event host receives an event from. LaunchPad's Azure Functions package makes a function for each.
/// </summary>
/// <param name="topic">The topic's name, which is the event's.</param>
/// <param name="name">The subscription's name.</param>
/// <param name="eventHost">The full name of the event host.</param>
/// <param name="receiver">Makes what handles the event. It is called once, when the application starts.</param>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class EventSubscription(string topic, string name, string eventHost, Func<IServiceProvider, IEventReceiver> receiver)
{
    /// <summary>
    ///     The topic's name, which is the event's.
    /// </summary>
    public string Topic { get; } = topic;

    /// <summary>
    ///     The subscription's name.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     The full name of the event host that receives the event.
    /// </summary>
    public string EventHost { get; } = eventHost;

    /// <summary>
    ///     Makes what handles the event. It is called once, when the application starts.
    /// </summary>
    public Func<IServiceProvider, IEventReceiver> Receiver { get; } = receiver;
}

/// <summary>
///     What receives the events of every <see cref="EventSubscription" /> in place of the receiver that runs for as long as the application
///     does. Where one is registered that receiver never starts, so no event is received by both.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IEventSubscriptionTriggers;
