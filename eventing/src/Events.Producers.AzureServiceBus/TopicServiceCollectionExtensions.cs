using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

/// <summary>
///     Registers what the event hosts over Azure Service Bus send with.
/// </summary>
[PublicAPI]
public static class TopicServiceCollectionExtensions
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

        services.AddTopic(topic);
        services.TryAddSingleton<SendingConnection>();
        return services;
    }
}
