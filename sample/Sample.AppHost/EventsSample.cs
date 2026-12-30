using System.Diagnostics;
using System.Text.Json;

using Azure.Messaging.ServiceBus;

/// <summary>
///     The events sample: Sample.LaunchControl publishes an event through its outbox, Sample.Tracking receives it through its inbox and pushes
///     what it finds to a browser. PostgreSQL and Service Bus run in containers.
/// </summary>
public static class EventsSample
{
    /// <summary>
    ///     Adds the two services, their databases and the emulator of Service Bus.
    /// </summary>
    /// <remarks>
    ///     Only these need Docker. Without it, the dashboard shows the containers as unhealthy and the two services as waiting, and the other
    ///     samples run.
    /// </remarks>
    public static void AddEventsSample(this IDistributedApplicationBuilder builder)
    {
        var postgres = builder.AddPostgres("postgres");

        // Floci (https://floci.io/floci-az/) is the emulator, and starts the broker, Apache Artemis, in a container of its own: hence the socket.
        var azure = builder.AddFlociAzure("azure").WithImageTag("0.20.0").WithDockerSocket();
        var serviceBus = azure.WithServiceBus("service-bus");

        // The page, the AsyncAPI documents and the database of the ground stations.
        var tracking = builder.AddSample("tracking", "Sample.Tracking")
                              .WithEventsSettings(postgres.AddDatabase("tracking-db", "tracking"), "tracking", azure, serviceBus)
                              .WithHttpHealthCheck("/health", endpointName: "http");
        tracking.WithUrl($"{tracking.GetEndpoint("https")}/", "Rockets in sight")
                .WithUrl($"{tracking.GetEndpoint("https")}/scalar", "Scalar");

        // It waits for the ground stations, as they create their subscription when they start: a topic drops what it gets before that.
        var launchControl = builder.AddSample("launch-control", "Sample.LaunchControl")
                                   .WithEventsSettings(postgres.AddDatabase("launches-db", "launches"), "launches", azure, serviceBus)
                                   .WithHttpHealthCheck("/health", endpointName: "http")
                                   .WaitFor(tracking);
        launchControl.WithUrl($"{launchControl.GetEndpoint("https")}/scalar", "Scalar")
                     .WithLaunchCommand("launch", "Launch a rocket", "Saturn V", "39A", "It is in sight at once.")
                     .WithLaunchCommand("launch-late", "Launch from pad 4E", "Europa", "4E", "It is in sight after five seconds: until then the handler answers Retry.")
                     .WithLaunchCommand("launch-unknown", "Launch from an unknown pad", "N1", "110/38", "No station tracks it: the handler answers Reject.")
                     .WithCommand(
                          "send-twice",
                          "Send one event twice",
                          context => SendTwice(serviceBus.Resource, context.CancellationToken),
                          new() { Description = "Sends one launch to Service Bus twice, as a sender may. Tracking handles it once.", IconName = "ArrowRepeatAll" }
                      );
    }

    private static IResourceBuilder<T> WithEventsSettings<T>(
        this IResourceBuilder<T> service,
        IResourceBuilder<PostgresDatabaseResource> database,
        string connectionName,
        IResourceBuilder<FlociAzureContainerResource> azure,
        IResourceBuilder<FlociAzureServiceBusResource> serviceBus
    ) where T : IResourceWithEnvironment, IResourceWithWaitSupport
    {
        var administration = azure.Resource.PrimaryEndpoint;
        return service.WithReference(database, connectionName)
                      .WithEnvironment("AzureServiceBus__ConnectionString", serviceBus)
                      // The emulator has its administration API on another port than its broker; a real namespace has one address for both.
                      .WithEnvironment(
                           "AzureServiceBus__AdministrationConnectionString",
                           $"Endpoint=sb://{administration.Property(EndpointProperty.HostAndPort)};SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=devkey;UseDevelopmentEmulator=true;"
                       )
                      .WithEnvironment("AzureServiceBus__CreateTopics", "true")
                      .WaitFor(database)
                      .WaitFor(serviceBus);
    }

    private static IResourceBuilder<T> WithLaunchCommand<T>(
        this IResourceBuilder<T> launchControl,
        string name,
        string displayName,
        string rocket,
        string pad,
        string description
    ) where T : IResourceWithEndpoints =>
        launchControl.WithHttpCommand(
            "/api/launches",
            displayName,
            endpointName: "http",
            commandName: name,
            commandOptions: new()
            {
                Method = HttpMethod.Post,
                Description = $"{rocket} leaves pad {pad}. {description}",
                IconName = "Rocket",
                IsHighlighted = name == "launch",
                PrepareRequest = context =>
                {
                    context.Request.Content = JsonContent.Create(new { rocket, pad });
                    return Task.CompletedTask;
                },
            }
        );

    /// <summary>
    ///     Sends the event as a service without LaunchPad would, and does it again, as one does that never heard whether the first arrived.
    /// </summary>
    private static async Task<ExecuteCommandResult> SendTwice(FlociAzureServiceBusResource serviceBus, CancellationToken cancellationToken)
    {
        var connectionString = await serviceBus.ConnectionStringExpression.GetValueAsync(cancellationToken);
        await using var client = new ServiceBusClient(connectionString);
        await using var sender = client.CreateSender("rocket.launched");

        var launch = new { launchId = Guid.CreateVersion7(), rocket = "Soyuz", pad = "39A", launchedAt = DateTimeOffset.UtcNow };
        var id = Guid.CreateVersion7().ToString();
        // One trace for both, so the dashboard shows the two deliveries together.
        var trace = $"00-{ActivityTraceId.CreateRandom()}-{ActivitySpanId.CreateRandom()}-01";
        for (var time = 0; time < 2; time++)
        {
            // The first is handled by then. Two at once are handled once as well, but fill the log with what the database says to the second.
            if (time > 0) await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
            await sender.SendMessageAsync(
                new(JsonSerializer.SerializeToUtf8Bytes(launch))
                {
                    ContentType = "application/json",
                    // The two properties that identify an event, and so what the inbox knows it by, and its name.
                    ApplicationProperties =
                    {
                        ["cloudEvents_id"] = id,
                        ["cloudEvents_source"] = "/launch-pad-telephone",
                        ["cloudEvents_type"] = "rocket.launched",
                        ["cloudEvents_specversion"] = "1.0",
                        ["traceparent"] = trace,
                    },
                },
                cancellationToken
            );
        }

        return CommandResults.Success($"Sent event {id} twice.");
    }
}
