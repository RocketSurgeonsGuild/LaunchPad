using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>
///     Registers what the event hosts over Azure Service Bus send and receive with.
/// </summary>
[PublicAPI]
public static class AzureServiceBusServiceCollectionExtensions
{
    /// <summary>
    ///     Registers a topic an event host sends to, and the application's connection to the namespace. The <c>Add{Host}</c> LaunchPad's analyzer
    ///     writes for the host calls it for each event the host lists. Adding a topic again changes nothing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="topic">The topic's name.</param>
    /// <returns>The service collection.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IServiceCollection AddAzureServiceBusTopic(this IServiceCollection services, string topic)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(topic);

        services.AddOptions<AzureServiceBusOptions>();
        services.TryAddSingleton<AzureServiceBusConnection>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, TopicCreator>());
        if (!Has<Topic>(services, existing => existing.Name == topic)) services.AddSingleton(new Topic(topic));
        return services;
    }

    /// <summary>
    ///     Registers a subscription an event host receives an event from. The <c>Add{Host}</c> LaunchPad's analyzer writes for the host calls it
    ///     for each event the host receives. Adding a subscription again changes nothing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="topic">The topic's name, which is the event's.</param>
    /// <param name="subscription">The subscription's name.</param>
    /// <param name="receiver">Makes what handles the event. It is called once, when the application starts.</param>
    /// <returns>The service collection.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IServiceCollection AddAzureServiceBusSubscription(this IServiceCollection services, string topic, string subscription, Func<IServiceProvider, IEventReceiver> receiver)
    {
        ArgumentException.ThrowIfNullOrEmpty(subscription);
        ArgumentNullException.ThrowIfNull(receiver);

        services.AddLogging();
        services.TryAddSingleton(TimeProvider.System);
        services.AddAzureServiceBusTopic(topic);
        if (Has<EventSubscription>(services, existing => existing.Topic == topic && existing.Name == subscription)) return services;

        services.AddSingleton(new EventSubscription(topic, subscription, receiver));
        services.TryAddSingleton<EventDeliveryHandler>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, SubscriptionReceiver>());
        return services;
    }

    private static bool Has<T>(IServiceCollection services, Func<T, bool> predicate) =>
        services.Any(service => !service.IsKeyedService && service.ImplementationInstance is T existing && predicate(existing));
}
