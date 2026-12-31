using Azure;
using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

/// <summary>A topic an event host sends to or receives from.</summary>
internal sealed record Topic(string Name);

/// <summary>A subscription an event host receives from.</summary>
internal sealed record TopicSubscription(string Topic, string Name);

/// <summary>
///     Creates the topics and subscriptions that don't exist when the application starts, where <see cref="AzureServiceBusOptions.CreateTopics" /> says so.
/// </summary>
internal sealed class TopicCreator(IOptions<AzureServiceBusOptions> options, IEnumerable<Topic> topics, IEnumerable<TopicSubscription> subscriptions) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.CreateTopics || DocumentBuild.IsRunning) return;

        var client = AzureServiceBusConnection.CreateAdministrationClient(options.Value);
        foreach (var topic in topics)
        {
            await CreateAsync(token => client.TopicExistsAsync(topic.Name, token), token => client.CreateTopicAsync(topic.Name, token), cancellationToken).ConfigureAwait(false);
        }

        foreach (var subscription in subscriptions)
        {
            var (topic, name) = (subscription.Topic, subscription.Name);
            await CreateAsync(token => client.SubscriptionExistsAsync(topic, name, token), token => client.CreateSubscriptionAsync(topic, name, token), cancellationToken)
               .ConfigureAwait(false);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task CreateAsync(Func<CancellationToken, Task<Response<bool>>> exists, Func<CancellationToken, Task> create, CancellationToken cancellationToken)
    {
        if (await exists(cancellationToken).ConfigureAwait(false)) return;
        try
        {
            await create(cancellationToken).ConfigureAwait(false);
        }
        // Another instance that started at the same time was first.
        catch (ServiceBusException e) when (e.Reason is ServiceBusFailureReason.MessagingEntityAlreadyExists) { }
    }
}
