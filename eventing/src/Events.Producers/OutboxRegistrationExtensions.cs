using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rocket.Surgery.LaunchPad.Events;

/// <summary>
///     Registers an outbox and what sends it. A package that keeps outboxes in a database calls it; an application calls that package.
/// </summary>
[PublicAPI]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class OutboxRegistrationExtensions
{
    /// <summary>
    ///     Adds an outbox, with an <see cref="IOutboxSender" /> and an <see cref="IRefusedEvents" /> of its own and the background service that sends every outbox of the application.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="outbox">The outbox's name, which no other outbox of the application may have.</param>
    /// <param name="store">Makes the store of the outbox. It is called once.</param>
    /// <returns>Whether the outbox is new; false when the application has it already, and nothing was changed.</returns>
    public static bool TryAddOutbox(this IServiceCollection services, string outbox, Func<IServiceProvider, IOutboxStore> store)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(outbox);
        ArgumentNullException.ThrowIfNull(store);

        if (Instances<OutboxName>(services).Any(existing => existing.Name == outbox)) return false;

        services.AddLaunchPadEvents();
        services.AddOptions<OutboxOptions>();
        services.AddSingleton(new OutboxName(outbox));
        services.AddKeyedSingleton(outbox, (provider, _) => store(provider));
        services.AddSingleton<IRefusedEvents>(provider => new RefusedEvents(outbox, provider.GetRequiredKeyedService<IOutboxStore>(outbox)));
        services.AddSingleton<IOutboxSender>(
            provider => new OutboxSender(
                outbox,
                provider.GetRequiredKeyedService<IOutboxStore>(outbox),
                provider,
                provider.GetServices<OutboxRegistration>(),
                provider.GetRequiredService<IOptions<OutboxOptions>>().Value,
                provider.GetRequiredService<TimeProvider>(),
                provider.GetRequiredService<ILogger<OutboxSender>>()
            )
        );
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, OutboxBackgroundService>());
        return true;
    }

    /// <summary>
    ///     Says what sends an event that is kept in an outbox.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="outbox">The outbox's name, as <see cref="TryAddOutbox" /> got it.</param>
    /// <param name="route">The event host and the event.</param>
    /// <param name="sender">Makes what sends the event. It is called once.</param>
    /// <returns>Whether the event is new; false when the outbox has it already, and nothing was changed.</returns>
    public static bool TryAddOutboxRoute(this IServiceCollection services, string outbox, OutboxRoute route, Func<IServiceProvider, IEventSender> sender)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(outbox);
        ArgumentNullException.ThrowIfNull(sender);

        if (Instances<OutboxRegistration>(services).Any(existing => existing.Outbox == outbox && existing.Route == route)) return false;

        services.AddSingleton(new OutboxRegistration(outbox, route, sender));
        return true;
    }

    private static IEnumerable<T> Instances<T>(IServiceCollection services) => services.Select(service => service.IsKeyedService ? null : service.ImplementationInstance).OfType<T>();
}
