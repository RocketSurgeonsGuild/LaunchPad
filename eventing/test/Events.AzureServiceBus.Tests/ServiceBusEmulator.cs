using Azure.Messaging.ServiceBus.Administration;

using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Configurations;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;

using Floci.Testcontainers.Az;

using Microsoft.Extensions.Logging.Abstractions;

using TUnit.Core.Interfaces;

namespace Events.AzureServiceBus.Tests;

/// <summary>
///     Floci's emulator of Azure (https://floci.io/floci-az/), with Service Bus alone, in a container, one for the whole run.
/// </summary>
/// <remarks>
///     It gets the Docker socket, because it starts the broker, Apache Artemis, in a container of its own. Both are removed when the run ends
///     or is killed. On Linux they are published to this machine only; Docker Desktop ignores the setting for that and publishes them on every
///     interface while the tests run. The emulator proves nothing about authentication, roles, TLS or throttling.
/// </remarks>
public sealed class ServiceBusEmulator : IAsyncInitializer, IAsyncDisposable
{
    private readonly INetwork _network;
    private readonly FlociAzContainer _container;

    public ServiceBusEmulator()
    {
        // The emulator can't be told where to publish the broker, so the network both are on says it. A release after 0.20.0 has a setting:
        // FLOCI_AZ_DOCKER_PUBLISH_LOOPBACK.
        var network = $"launchpad-{Guid.NewGuid():n}";
        _network = new NetworkBuilder()
                  .WithName(network)
                  .WithCreateParameterModifier(parameters => parameters.Options = new Dictionary<string, string> { ["com.docker.network.bridge.host_binding_ipv4"] = "127.0.0.1" })
                  .Build();
        _container = new FlociAzBuilder("floci/floci-az:0.20.0")
                    .WithServiceBus(new() { Mocked = false, StartOnBoot = true, AmqpPort = 0, AmqpTlsPort = 0 })
                    .WithNetwork(_network)
                    .WithEnvironment("FLOCI_AZ_DOCKER_NETWORK", network)
                    .Build();
    }

    public string ConnectionString { get; private set; } = "";

    public string AdministrationConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        // Testcontainers' own cleanup knows the emulator, not the containers the emulator starts.
        var reaper = await ResourceReaper.GetAndStartDefaultAsync(TestcontainersSettings.OS.DockerEndpointAuthConfig, NullLogger.Instance);
        await reaper.RegisterFilterAsync($"label=floci_namespace={_container.ResourceNamespace}");
        await _network.CreateAsync();
        await _container.StartAsync();
        ConnectionString = await _container.GetServiceBusConnectionStringAsync("default");
        AdministrationConnectionString = $"Endpoint=sb://{new Uri(_container.GetEndpoint()).Authority};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=devkey;UseDevelopmentEmulator=true;";
    }

    /// <summary>Creates a topic, and a subscription of it, unless they are there, as whatever deploys a namespace does.</summary>
    public async Task CreateAsync(string topic, string? subscription, CancellationToken cancellationToken)
    {
        var administration = new ServiceBusAdministrationClient(AdministrationConnectionString);
        if (!await administration.TopicExistsAsync(topic, cancellationToken)) await administration.CreateTopicAsync(topic, cancellationToken);
        if (subscription is null || await administration.SubscriptionExistsAsync(topic, subscription, cancellationToken)) return;
        await administration.CreateSubscriptionAsync(topic, subscription, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
        await _network.DisposeAsync();
    }
}

/// <summary>Skips what needs containers on a machine where Docker doesn't run. CI always has it, so there the tests fail without it.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class NeedsDockerAttribute() : SkipAttribute("Docker isn't running")
{
    public override async Task<bool> ShouldSkip(TestRegisteredContext context)
    {
        if (Environment.GetEnvironmentVariable("CI") is { Length: > 0 }) return false;
        try
        {
            using var client = TestcontainersSettings.OS.DockerEndpointAuthConfig.GetDockerClientBuilder().Build();
            await client.System.PingAsync();
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }
}
