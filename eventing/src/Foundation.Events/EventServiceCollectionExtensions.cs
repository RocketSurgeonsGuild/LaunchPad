using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Registers what an application publishes events with.
/// </summary>
[PublicAPI]
public static class EventServiceCollectionExtensions
{
    /// <summary>
    ///     Adds the <see cref="IEventPublisher" />. <c>EventsJoint</c> calls it in every application that references this package, and so does the <c>Add{Host}</c>
    ///     of every event host.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddLaunchPadEvents(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLogging();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<IEventPublisher, EventPublisher>();
        return services;
    }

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
