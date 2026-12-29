using Azure.Core;
using Azure.Messaging.ServiceBus;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>
///     Where the event hosts over Azure Service Bus send their events, and how. Set <see cref="FullyQualifiedNamespace" /> and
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
    ///     <c>Azure Service Bus Data Sender</c>, and <c>Azure Service Bus Data Owner</c> when <see cref="CreateTopics" /> is on.
    /// </summary>
    public TokenCredential? Credential { get; set; }

    /// <summary>
    ///     A connection string of the namespace, in place of <see cref="FullyQualifiedNamespace" /> and <see cref="Credential" />. The emulator
    ///     has one.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>
    ///     Whether the application creates the topics its event hosts send to when it starts, unless they exist. It is off by default, and meant
    ///     for local development and tests: a topic it creates has the namespace's defaults, and deploying the namespace is where a production
    ///     topic gets its settings.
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
    ///     Changes the client's other options, such as <see cref="ServiceBusClientOptions.TransportType" /> or a proxy. Its retry options are
    ///     LaunchPad's: they follow from <see cref="SendTimeout" />.
    /// </summary>
    public Action<ServiceBusClientOptions>? ConfigureClient { get; set; }
}
