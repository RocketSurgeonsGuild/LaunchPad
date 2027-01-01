using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Registers what an application publishes and pushes events with.
/// </summary>
[PublicAPI]
public static class EventPublisherServiceCollectionExtensions
{
    /// <summary>
    ///     Adds the <see cref="IEventPublisher" /> and the <see cref="IEventPusher" />. <c>EventsJoint</c> calls it in every application that references this package, and so does the <c>Add{Host}</c>
    ///     of every event host that sends.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddLaunchPadEvents(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLogging();
        services.AddOptions();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IEventPusher, EventPusher>();
        services.TryAddScoped<IEventPublisher, EventPublisher>();
        return services;
    }
}
