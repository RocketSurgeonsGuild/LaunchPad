using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus.AzureFunctions;

/// <summary>
///     How the Azure Functions host reaches the namespace the event hosts receive from. What handles the events reads
///     <see cref="AzureServiceBusOptions" />, as in an application that is always running.
/// </summary>
[PublicAPI]
public sealed class ServiceBusTriggerOptions
{
    /// <summary>
    ///     The name of the application setting with the connection, <c>ServiceBus</c> by default. The setting holds a connection string, or
    ///     settings that start with the name say which identity to use, such as <c>ServiceBus__fullyQualifiedNamespace</c>.
    /// </summary>
    /// <remarks>
    ///     The host receives, in a process of its own, and it also decides from outside the application when to start it. So neither
    ///     <see cref="AzureServiceBusOptions.ConnectionString" /> nor <see cref="AzureServiceBusOptions.Credential" /> can tell it.
    /// </remarks>
    public string Connection
    {
        get;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            field = value;
        }
    } = "ServiceBus";
}
