using Azure.Messaging.ServiceBus.Administration;

using CommunityToolkit.Aspire.Hosting.Floci;

/// <summary>Azure Service Bus for the showcase, from Floci's emulator (https://floci.io/floci-az/).</summary>
internal static class ServiceBus
{
    /// <summary>
    ///     Every event that crosses Service Bus, with the subscriptions that get it. A topic has the name of its event, and a subscription that
    ///     of the event host that receives: <c>[EventHost(EventTransport.AzureServiceBus, Subscription = "launch-site")]</c>. The AsyncAPI
    ///     document of each service lists the same (obj/Showcase.*_internal.json, and /scalar when it runs).
    /// </summary>
    private static readonly (string Topic, string[] Subscriptions)[] Topics =
    [
        // the factory
        ( "factory.booster-completed", ["launch-site", "control-room"] ),
        ( "factory.payload-completed", ["launch-site", "control-room"] ),
        // the launch site
        ( "launch-site.launch-planned", ["control-room"] ),
        ( "launch-site.launch-cancelled", ["control-room"] ),
        ( "launch-site.booster-ready", ["control-room"] ),
        // the control room
        ( "control-room.rocket-launched", ["launch-site", "archive"] ),
        ( "control-room.rocket-lost", ["launch-site", "archive"] ),
        ( "control-room.booster-returned", ["launch-site", "archive"] ),
        ( "control-room.booster-lost", ["launch-site", "archive"] ),
        ( "control-room.payload-deployed", ["launch-site", "archive"] ),
        // the mission archive. Nobody has asked to hear of it yet, so the topic keeps nothing.
        ( "archive.mission-closed", [] ),
    ];

    public static IResourceBuilder<FlociAzureServiceBusResource> AddShowcaseServiceBus(this IDistributedApplicationBuilder builder)
    {
        // The emulator starts its broker, Apache Artemis, in a container of its own: hence the Docker socket.
        var azure = builder.AddFlociAzure("azure").WithImageTag("0.20.0").WithDockerSocket();
        var serviceBus = azure.WithServiceBus("service-bus");
        // Whatever waits for Service Bus waits until this is done: a topic drops what it gets before it has a subscription.
        serviceBus.OnResourceReady((_, _, cancellationToken) => CreateTopics(azure.Resource, cancellationToken));
        return serviceBus;
    }

    /// <summary>
    ///     Creates the topics and subscriptions, which is what Bicep, Terraform or Pulumi does for a real namespace. LaunchPad creates neither.
    /// </summary>
    private static async Task CreateTopics(FlociAzureContainerResource azure, CancellationToken cancellationToken)
    {
        // The emulator has its administration API on another port than its broker; a real namespace has one address for both.
        var address = await azure.PrimaryEndpoint.Property(EndpointProperty.HostAndPort).GetValueAsync(cancellationToken);
        var administration = new ServiceBusAdministrationClient(
            $"Endpoint=sb://{address};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=devkey;UseDevelopmentEmulator=true;"
        );
        foreach (var (topic, subscriptions) in Topics)
        {
            // They are there already when the emulator was only started again.
            if (!await administration.TopicExistsAsync(topic, cancellationToken)) await administration.CreateTopicAsync(topic, cancellationToken);
            foreach (var subscription in subscriptions)
            {
                if (await administration.SubscriptionExistsAsync(topic, subscription, cancellationToken)) continue;
                await administration.CreateSubscriptionAsync(topic, subscription, cancellationToken);
            }
        }
    }
}
