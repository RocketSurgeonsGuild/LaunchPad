using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Registers the outbox of event hosts.
/// </summary>
[PublicAPI]
public static class OutboxServiceCollectionExtensions
{
    /// <summary>
    ///     Keeps an event an event host lists in the outbox of <typeparamref name="TContext" />, adds the outbox to that context's model, and
    ///     starts what sends it. The <c>Add{Host}</c> LaunchPad's analyzer writes for an event host over a broker calls it for each event the host
    ///     lists. Adding an event of a host again changes nothing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="eventHost">The full name of the event host. It is stored with the event, so what is in the outbox needs it to be sent.</param>
    /// <param name="eventName">The event's name on the wire, which is stored too.</param>
    /// <param name="sender">Makes what sends the event. It is called once.</param>
    /// <typeparam name="TContext">The context the application saves its changes with.</typeparam>
    /// <typeparam name="TEvent">The event's type.</typeparam>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddOutboxEvent<TContext, TEvent>(this IServiceCollection services, string eventHost, string eventName, Func<IServiceProvider, IEventSender> sender)
        where TContext : DbContext
        where TEvent : notnull
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(eventHost);
        ArgumentException.ThrowIfNullOrEmpty(eventName);
        ArgumentNullException.ThrowIfNull(sender);

        var routes = services.Select(service => service.IsKeyedService ? null : service.ImplementationInstance).OfType<OutboxRoute<TContext>>().ToArray();
        if (Array.Exists(routes, route => route.EventHost == eventHost && route.EventName == eventName)) return services;

        services.AddLaunchPadEvents();
        services.AddOptions<OutboxOptions>();
        if (routes.Length == 0)
        {
            services.ConfigureDbContext<TContext>(static options => ( (IDbContextOptionsBuilderInfrastructure)options ).AddOrUpdateExtension(new EventsOptionsExtension()));
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, OutboxSender<TContext>>());
        }

        services.AddSingleton(new OutboxRoute<TContext>(eventHost, eventName, sender));
        services.AddScoped<IEventOutbox<TEvent>>(
            provider => new Outbox<TContext, TEvent>(
                provider.GetRequiredService<TContext>(),
                eventHost,
                eventName,
                provider.GetRequiredService<IOptions<JsonSerializerOptions>>(),
                provider.GetRequiredService<ILogger<Outbox<TContext, TEvent>>>()
            )
        );
        return services;
    }
}
