using Azure.Core;
using Azure.Messaging.ServiceBus;

using Rocket.Surgery.LaunchPad.Durations;

namespace Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

/// <summary>
///     Where the event hosts over Azure Service Bus send and receive their events, and how. Set <see cref="FullyQualifiedNamespace" /> and
///     <see cref="Credential" />, or <see cref="ConnectionString" />.
/// </summary>
[PublicAPI]
public sealed class AzureServiceBusOptions
{
    /// <summary>
    ///     The host name of the namespace, such as <c>launches.servicebus.windows.net</c>.
    /// </summary>
    public string? FullyQualifiedNamespace { get; set; }

    /// <summary>
    ///     Who the application is to the namespace, such as a <c>ManagedIdentityCredential</c> of Azure.Identity. It needs the role
    ///     <c>Azure Service Bus Data Sender</c> to send and <c>Azure Service Bus Data Receiver</c> to receive, and
    ///     <c>Azure Service Bus Data Owner</c> when <see cref="CreateTopics" /> is on.
    /// </summary>
    public TokenCredential? Credential { get; set; }

    /// <summary>
    ///     A connection string of the namespace, in place of <see cref="FullyQualifiedNamespace" /> and <see cref="Credential" />. The emulator
    ///     has one.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    ///     Whether the application creates the topics of its event hosts and the subscriptions they receive from when it starts, unless they
    ///     exist. It is off by default, and meant for local development and tests: what it creates has the namespace's defaults, and deploying
    ///     the namespace is where a production topic or subscription gets its settings.
    /// </summary>
    public bool CreateTopics { get; set; }

    /// <summary>
    ///     The connection string <see cref="CreateTopics" /> uses, where it is another one: the emulator manages its topics on another port.
    /// </summary>
    public string? AdministrationConnectionString { get; set; }

    /// <summary>
    ///     The CloudEvents <c>source</c> of every event, a URI reference that says which application it is from. It is
    ///     <c>/{ApplicationName}</c> by default, from the host's environment.
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    ///     How long one send may take, ten seconds by default. The outbox is leased to one instance while it sends, so this can't be long: a
    ///     send that failed is tried again by the outbox and not by the client.
    /// </summary>
    public TimeSpan SendTimeout
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, TimeSpan.FromSeconds(1));
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, TimeSpan.FromMinutes(5));
            field = value;
        }
    } = TimeSpan.FromSeconds(10);

    /// <summary>
    ///     Whether the application receives the events its event hosts list with <c>[Receives&lt;TEvent&gt;]</c>, as it does by default. Turn it
    ///     off for an instance that should leave them to the others.
    /// </summary>
    public bool Receive { get; set; } = true;

    /// <summary>
    ///     How many events of one subscription this instance handles at a time, ten by default. Those that wait to be delivered again have a limit
    ///     of their own, <see cref="MaxWaitingEvents" />.
    /// </summary>
    public int MaxConcurrentEvents
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 10;

    /// <summary>
    ///     How many events of one subscription can wait on this instance to be delivered again, while it goes on with others, 100 by default. Each
    ///     stays locked to the instance and in its memory. One more counts towards <see cref="MaxConcurrentEvents" /> while it waits, so an
    ///     instance whose handlers all fail stops taking events once it has this many and those.
    /// </summary>
    public int MaxWaitingEvents
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);
            field = value;
        }
    } = 100;

    /// <summary>
    ///     Whether every event that waits to be delivered again counts towards <see cref="MaxConcurrentEvents" />, which it doesn't by default. An
    ///     instance then stops taking events as soon as that many wait, and <see cref="MaxWaitingEvents" /> has no effect.
    /// </summary>
    public bool CountWaitingEvents { get; set; }

    /// <summary>
    ///     How long a handler may take, five minutes by default. The event stays locked to this instance for as long. After that the handler's
    ///     cancellation token is cancelled, and the event is delivered again.
    /// </summary>
    public TimeSpan MaxHandlingTime { get; set => field = DurationRange.Check(value, TimeSpan.FromMilliseconds(1), TimeSpan.FromDays(1), nameof(MaxHandlingTime)); } = TimeSpan.FromMinutes(5);

    /// <summary>
    ///     How long an event that could not be handled waits before it is delivered the second time, two seconds by default. The wait doubles
    ///     with each delivery, up to <see cref="MaxRetryDelay" />. A handler that answers a <c>Retry</c> with a delay decides it itself.
    /// </summary>
    /// <remarks>
    ///     With the defaults, the ten deliveries a subscription allows by default take more than thirteen minutes, so an outage that is
    ///     shorter costs no event.
    /// </remarks>
    public TimeSpan RetryDelay { get; set => field = DurationRange.Check(value, TimeSpan.Zero, TimeSpan.FromDays(1), nameof(RetryDelay)); } = TimeSpan.FromSeconds(2);

    /// <summary>
    ///     The longest an event waits before it is delivered again, five minutes by default, whoever decides the delay. The event stays locked
    ///     to this instance until then, as Azure Service Bus itself has no delay between deliveries.
    /// </summary>
    public TimeSpan MaxRetryDelay { get; set => field = DurationRange.Check(value, TimeSpan.Zero, TimeSpan.FromDays(1), nameof(MaxRetryDelay)); } = TimeSpan.FromMinutes(5);

    /// <summary>
    ///     Changes the client's other options, such as <see cref="ServiceBusClientOptions.TransportType" /> or a proxy. An application that
    ///     sends and receives has a client for each, and this is called for both. The retry options are for receiving only: those for sending
    ///     follow from <see cref="SendTimeout" />.
    /// </summary>
    public Action<ServiceBusClientOptions>? ConfigureClient { get; set; }

    /// <summary>How long an event waits after its delivery number <paramref name="deliveryCount" /> failed.</summary>
    internal TimeSpan DelayAfter(int deliveryCount, TimeSpan? requested)
    {
        // Thirty doublings are far past the longest delay there can be.
        var delay = requested ?? RetryDelay * Math.Pow(2, Math.Clamp(deliveryCount - 1, 0, 30));
        return delay < TimeSpan.Zero ? TimeSpan.Zero : delay < MaxRetryDelay ? delay : MaxRetryDelay;
    }
}
