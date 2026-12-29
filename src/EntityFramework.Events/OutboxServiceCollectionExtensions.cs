using System.Text.Json;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
    ///     Keeps an event an event host lists in the outbox of <typeparamref name="TContext" />, adds the outbox to that context's model, pushes
    ///     the events that go to connected clients once that context's changes are committed, and registers what sends it (<see cref="IOutboxSender" />). The <c>Add{Host}</c> LaunchPad's analyzer writes for an event host over a broker calls it for each event the host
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

        var outbox = typeof(TContext).ToString();
        if (!services.TryAddOutboxRoute(outbox, new(eventHost, eventName), sender)) return services;

        if (services.TryAddOutbox(outbox, static provider => new OutboxStore<TContext>(provider.GetRequiredService<IServiceScopeFactory>(), provider.GetRequiredService<EventsDatabase<TContext>>(), provider.GetRequiredService<OutboxTables>())))
        {
            services.AddEventsTo<TContext>();
        }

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

    /// <summary>
    ///     Adds the tables to a context's model, watches its commits, and has events only clients get wait for its transactions. A context with
    ///     both an outbox and an inbox needs it once.
    /// </summary>
    internal static void AddEventsTo<TContext>(this IServiceCollection services)
        where TContext : DbContext
    {
        if (services.Any(service => !service.IsKeyedService && service.ImplementationType == typeof(OutboxTransaction<TContext>))) return;

        services.ConfigureDbContext<TContext>(static options => ( (IDbContextOptionsBuilderInfrastructure)options ).AddOrUpdateExtension(new EventsOptionsExtension()));
        services.AddOptions();
        services.AddSingleton<EventsDatabase<TContext>>();
        services.TryAddSingleton<OutboxTables>();
        services.AddScoped<IEventTransaction, OutboxTransaction<TContext>>();
    }
}
