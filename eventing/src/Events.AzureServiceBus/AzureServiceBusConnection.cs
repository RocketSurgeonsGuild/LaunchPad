using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

/// <summary>
///     The application's one connection to the namespace for sending, which every topic's sender shares.
/// </summary>
internal sealed class AzureServiceBusConnection : IAsyncDisposable
{
    // How long the client waits by itself after the namespace said it was too busy, before it sends again.
    private static readonly TimeSpan _busyDelay = TimeSpan.FromSeconds(10);

    private readonly AzureServiceBusOptions _options;
    private readonly ServiceBusClient _client;

    public AzureServiceBusConnection(IOptions<AzureServiceBusOptions> options, IHostEnvironment environment)
    {
        _options = options.Value;
        Source = _options.Source ?? "/" + Uri.EscapeDataString(environment.ApplicationName);

        var client = new ServiceBusClientOptions();
        _options.ConfigureClient?.Invoke(client);
        // The outbox tries again, and knows how long it has the lease for. The client's own retries would go on past that.
        client.RetryOptions = new() { MaxRetries = 0, TryTimeout = _options.SendTimeout };
        _client = CreateClient(_options, client);
    }

    public string Source { get; }

    public TimeSpan SendTimeout => _options.SendTimeout;

    /// <summary>
    ///     The longest one call can take. Cancelling at <see cref="SendTimeout" /> stops a send at once, but not a connection or a link that is
    ///     being opened, which ends at its own timeout.
    /// </summary>
    public TimeSpan MaxSendDuration => ( 3 * _options.SendTimeout ) + _busyDelay;

    public ServiceBusSender CreateSender(string topic) => _client.CreateSender(topic);

    public ServiceBusAdministrationClient CreateAdministrationClient() =>
        _options switch
        {
            { AdministrationConnectionString: { Length: > 0 } connectionString } => new(connectionString),
            { ConnectionString: { Length: > 0 } connectionString } => new(connectionString),
            { FullyQualifiedNamespace: { Length: > 0 } name, Credential: { } credential } => new(name, credential),
            _ => throw NotConfigured(),
        };

    public ValueTask DisposeAsync() => _client.DisposeAsync();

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
