using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureServiceBus;

/// <summary>
///     Registers what the event hosts over Azure Service Bus receive with.
/// </summary>
[PublicAPI]
public static class SubscriptionServiceCollectionExtensions
{
    /// <summary>
    ///     Registers a subscription an event host receives an event from. The <c>Add{Host}</c> LaunchPad's analyzer writes for the host calls it
    ///     for each event the host receives. Adding a subscription again changes nothing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="topic">The topic's name, which is the event's.</param>
    /// <param name="subscription">The subscription's name.</param>
    /// <param name="eventHost">The full name of the event host, which the metrics have.</param>
    /// <param name="receiver">Makes what handles the event. It is called once, when the application starts.</param>
    /// <returns>The service collection.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IServiceCollection AddAzureServiceBusSubscription(this IServiceCollection services, string topic, string subscription, string eventHost, Func<IServiceProvider, IEventReceiver> receiver)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(topic);
        ArgumentException.ThrowIfNullOrEmpty(subscription);
        ArgumentException.ThrowIfNullOrEmpty(eventHost);
        ArgumentNullException.ThrowIfNull(receiver);

        services.AddLogging();
        services.AddOptions<AzureServiceBusOptions>();
        services.TryAddSingleton(TimeProvider.System);
        if (services.Any(service => !service.IsKeyedService && service.ImplementationInstance is EventSubscription existing && existing.Topic == topic && existing.Name == subscription)) return services;

        services.AddSingleton(new EventSubscription(topic, subscription, eventHost, receiver));
        services.TryAddSingleton<EventDeliveryHandler>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, SubscriptionReceiver>());
        return services;
    }
}
