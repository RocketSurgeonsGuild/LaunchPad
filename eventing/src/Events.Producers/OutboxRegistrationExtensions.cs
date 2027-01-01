using System.ComponentModel;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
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
    ///     Adds an outbox, with an <see cref="IOutboxSender" />, an <see cref="IRefusedEvents" /> and a health check of its own, and the
    ///     background services that send and measure every outbox of the application, unless <see cref="RemoveOutboxBackgroundServices" /> was called.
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
        services.AddKeyedSingleton<IRefusedEvents>(outbox, (provider, _) => new RefusedEvents(provider.GetRequiredKeyedService<IOutboxStore>(outbox)));
        // The same one without its key, for an application that has one outbox.
        services.AddSingleton(provider => provider.GetRequiredKeyedService<IRefusedEvents>(outbox));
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
        services.TryAddSingleton<OutboxMonitor>();
        services.TryAddSingleton<IOutboxMonitor>(static provider => provider.GetRequiredService<OutboxMonitor>());
        if (services.All(static service => service.ServiceType != typeof(NoOutboxBackgroundServices)))
        {
            // The sender after it, which is told to stop first then, as an application stops its services in the opposite order.
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, OutboxMonitorService>());
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, OutboxBackgroundService>());
        }

        // Only that there is one: an application without health checks has nothing that asks it.
        services.AddOptions<HealthCheckServiceOptions>()
                .Configure<IOptions<OutboxHealthOptions>>(
                     (checks, options) => checks.Registrations.Add(
                         new(
                             OutboxHealthCheck.NameOf(outbox),
                             provider => ActivatorUtilities.CreateInstance<OutboxHealthCheck>(provider, outbox),
                             options.Value.FailureStatus,
                             ["events", "outbox"]
                         )
                     )
                 );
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

    /// <summary>
    ///     Leaves the background services that send and measure the outboxes out of the application, also for an outbox that is added later: for a
    ///     place to run that stops an application while it has nothing to do, such as Azure Functions. Something else has to call
    ///     <see cref="IOutboxSender.SendAllAsync" /> there, or nothing is sent, and <see cref="IOutboxMonitor.MeasureAsync" />, or the outboxes have no
    ///     metrics. The settings of an outbox are then checked when it is sent for the first time.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection RemoveOutboxBackgroundServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The event hosts of the application can be registered before this or after it.
        services.TryAddSingleton<NoOutboxBackgroundServices>();
        foreach (var service in services.Where(static service => !service.IsKeyedService && ( service.ImplementationType == typeof(OutboxBackgroundService) || service.ImplementationType == typeof(OutboxMonitorService) )).ToArray()) services.Remove(service);
        return services;
    }

    private static IEnumerable<T> Instances<T>(IServiceCollection services) => services.Select(service => service.IsKeyedService ? null : service.ImplementationInstance).OfType<T>();
}

/// <summary>Says that the application has no background services for its outboxes.</summary>
internal sealed class NoOutboxBackgroundServices;
