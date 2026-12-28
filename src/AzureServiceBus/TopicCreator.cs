using System.Reflection;

using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>A topic an event host sends to.</summary>
internal sealed record Topic(string Name);

/// <summary>
///     Creates the topics that don't exist when the application starts, where <see cref="AzureServiceBusOptions.CreateTopics" /> says so.
/// </summary>
internal sealed class TopicCreator(IOptions<AzureServiceBusOptions> options, IEnumerable<Topic> topics, IServiceProvider services) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Microsoft.Extensions.ApiDescription.Server starts the application's hosted services when a build writes its OpenAPI documents.
        if (!options.Value.CreateTopics || Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider") return;

        var client = services.GetRequiredService<AzureServiceBusConnection>().CreateAdministrationClient();
        foreach (var topic in topics)
        {
            if (await client.TopicExistsAsync(topic.Name, cancellationToken).ConfigureAwait(false)) continue;
            try
            {
                await client.CreateTopicAsync(topic.Name, cancellationToken).ConfigureAwait(false);
            }
            // Another instance that started at the same time was first.
            catch (ServiceBusException e) when (e.Reason is ServiceBusFailureReason.MessagingEntityAlreadyExists) { }
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
