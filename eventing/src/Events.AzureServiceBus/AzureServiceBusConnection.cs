using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;

namespace Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

/// <summary>
///     Connects to the namespace the options say. Sending and receiving have a client each, as the one for receiving tries again by itself.
/// </summary>
internal static class AzureServiceBusConnection
{
    /// <summary>A client that manages the topics of the namespace.</summary>
    public static ServiceBusAdministrationClient CreateAdministrationClient(AzureServiceBusOptions options) =>
        options switch
        {
            { AdministrationConnectionString: { Length: > 0 } connectionString } => new(connectionString),
            { ConnectionString: { Length: > 0 } connectionString } => new(connectionString),
            { FullyQualifiedNamespace: { Length: > 0 } name, Credential: { } credential } => new(name, credential),
            _ => throw NotConfigured(),
        };

    /// <summary>A client of the namespace the options say.</summary>
    public static ServiceBusClient CreateClient(AzureServiceBusOptions options, ServiceBusClientOptions client) =>
        options switch
        {
            { ConnectionString: { Length: > 0 } connectionString } => new(connectionString, client),
            { FullyQualifiedNamespace: { Length: > 0 } name, Credential: { } credential } => new(name, credential, client),
            _ => throw NotConfigured(),
        };

    private static InvalidOperationException NotConfigured() =>
        new(
            $"An event host is on Azure Service Bus, but {nameof(AzureServiceBusOptions)} says no namespace: set {nameof(AzureServiceBusOptions.FullyQualifiedNamespace)} and {nameof(AzureServiceBusOptions.Credential)}, or {nameof(AzureServiceBusOptions.ConnectionString)}."
        );
}
