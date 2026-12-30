using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

/// <summary>
///     Registers what sending and receiving share: the options, and what creates the topics and subscriptions of the application.
/// </summary>
internal static class AzureServiceBusServiceCollectionExtensions
{
    /// <summary>Adds a topic of the application, unless it is there.</summary>
    public static void AddTopic(this IServiceCollection services, string topic)
    {
        services.AddOptions<AzureServiceBusOptions>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, TopicCreator>());
        services.TryAddInstance(new Topic(topic));
    }

    /// <summary>Adds a subscription of the application and its topic.</summary>
    /// <returns>Whether it wasn't there.</returns>
    public static bool AddSubscription(this IServiceCollection services, string topic, string subscription)
    {
        services.AddTopic(topic);
        return services.TryAddInstance(new TopicSubscription(topic, subscription));
    }

    private static bool TryAddInstance<T>(this IServiceCollection services, T instance)
        where T : class
    {
        if (services.Any(service => !service.IsKeyedService && service.ImplementationInstance is T existing && existing.Equals(instance))) return false;

        services.AddSingleton(instance);
        return true;
    }
}
