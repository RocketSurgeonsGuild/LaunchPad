using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Rocket.Surgery.LaunchPad.AzureServiceBus;

/// <summary>
///     Registers what the event hosts over Azure Service Bus send with.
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
        if (!services.Any(service => !service.IsKeyedService && service.ImplementationInstance is Topic existing && existing.Name == topic)) services.AddSingleton(new Topic(topic));
        return services;
    }
}
