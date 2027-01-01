using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;

namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;

/// <summary>
///     Registers what the event hosts over Azure Service Bus send with.
/// </summary>
[PublicAPI]
public static class SenderServiceCollectionExtensions
{
    /// <summary>
    ///     Registers the application's connection to the namespace, with which it sends. The <c>Add{Host}</c> LaunchPad's analyzer writes for a
    ///     host that sends calls it. Calling it again changes nothing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IServiceCollection AddAzureServiceBusSender(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddOptions<AzureServiceBusOptions>();
        services.TryAddSingleton<SendingConnection>();
        return services;
    }
}
