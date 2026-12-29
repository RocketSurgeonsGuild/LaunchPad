using Azure;
using Azure.Messaging.ServiceBus;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>A topic an event host sends to or receives from.</summary>
internal sealed record Topic(string Name);

/// <summary>A subscription an event host receives an event from, and what makes the event's receiver.</summary>
internal sealed record Subscription(string Topic, string Name, Func<IServiceProvider, IEventReceiver> Receiver);

/// <summary>
///     Creates the topics and subscriptions that don't exist when the application starts, where <see cref="AzureServiceBusOptions.CreateTopics" /> says so.
/// </summary>
internal sealed class TopicCreator(IOptions<AzureServiceBusOptions> options, IEnumerable<Topic> topics, IEnumerable<Subscription> subscriptions, IServiceProvider services) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Value.CreateTopics || BuildTime.WritesDocuments) return;

        var client = services.GetRequiredService<AzureServiceBusConnection>().CreateAdministrationClient();
        foreach (var topic in topics)
        {
            await CreateAsync(token => client.TopicExistsAsync(topic.Name, token), token => client.CreateTopicAsync(topic.Name, token), cancellationToken).ConfigureAwait(false);
        }

        foreach (var (topic, name, _) in subscriptions)
        {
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
