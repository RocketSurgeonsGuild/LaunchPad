using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;

/// <summary>
///     Registers the clients of an event host over server-sent events. The code LaunchPad's analyzer writes for the host calls it.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ServerSentEventsEventHost
{
    /// <summary>
    ///     Adds the clients of an event host, and what counts those of all hosts together.
    /// </summary>
    /// <typeparam name="TClients">The clients of the event host.</typeparam>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddClients<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TClients>(IServiceCollection services)
        where TClients : ServerSentEventsClients
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(
            static provider =>
            {
                var options = provider.GetRequiredService<IOptions<ServerSentEventsOptions>>().Value;
                return new ConnectionLimits(options.MaxConnectionsPerUser, options.MaxConnections, "server_sent_events");
            }
        );
        services.TryAddSingleton<TClients>();
        return services;
    }
}
