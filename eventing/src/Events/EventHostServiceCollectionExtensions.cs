using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Registers what an application's event hosts say of themselves.
/// </summary>
[PublicAPI]
public static class EventHostServiceCollectionExtensions
{
    /// <summary>
    ///     Adds what an event host sends, how, and where, which the AsyncAPI documents are written from. The <c>Add{Host}</c> of every event host
    ///     calls it. A host that is added already is not added again.
    /// </summary>
    /// <remarks>
    ///     It is registered as an instance, so a Joint can read which documents the application's hosts have before the application is built.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="host">The event host.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddEventHost(this IServiceCollection services, EventHostMetadata host)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(host);

        foreach (var service in services)
        {
            if (!service.IsKeyedService && ReferenceEquals(service.ImplementationInstance, host)) return services;
        }

        services.AddSingleton(host);
        return services;
    }
}
