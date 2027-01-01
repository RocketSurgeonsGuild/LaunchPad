using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

/// <summary>
///     Registers the inbox of event hosts.
/// </summary>
[PublicAPI]
public static class InboxServiceCollectionExtensions
{
    /// <summary>
    ///     Handles an event an event host receives once: it is recorded in the inbox of <typeparamref name="TContext" /> in the same transaction
    ///     as the changes of its handler, and skipped when it is delivered again. It adds the inbox to that context's model, and what deletes
    ///     old events from it (<see cref="IInboxCleaner" />). The <c>Add{Host}</c> LaunchPad's analyzer writes for an event host over a broker
    ///     calls it for each event the host receives, unless the host sets <c>Inbox = false</c>. Adding an event of a subscription again changes
    ///     nothing.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="subscription">The subscription the event is received from. It is stored with the event.</param>
    /// <param name="eventName">The event's name on the wire, which is stored too.</param>
    /// <typeparam name="TContext">The context the handler saves its changes with.</typeparam>
    /// <typeparam name="TRequest">The request of the received event.</typeparam>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddInboxEvent<TContext, TRequest>(this IServiceCollection services, string subscription, string eventName)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrEmpty(subscription);
        ArgumentException.ThrowIfNullOrEmpty(eventName);

        var route = new InboxRoute(typeof(TRequest), subscription);
        if (services.Any(service => !service.IsKeyedService && route.Equals(service.ImplementationInstance))) return services;

        services.AddSingleton(route);
        if (services.TryAddInbox(
                typeof(TContext).ToString(),
                static provider => new InboxStore<TContext>(
                    provider.GetRequiredService<IServiceScopeFactory>(),
                    provider.GetRequiredService<EventsDatabase<TContext>>(),
                    provider.GetRequiredService<TimeProvider>()
                )
            ))
        {
            services.ConfigureDbContext<TContext>(static options => ( (IDbContextOptionsBuilderInfrastructure)options ).AddOrUpdateExtension(new InboxOptionsExtension()));
            services.AddEventsDatabase<TContext>(CreateCheckRow);
            services.ConfigureDbContext<TContext>(static (provider, options) => RecordingLoggerFactory.Use(provider, options));
        }

        services.TryAddScoped<InboxScope<TContext>>();
        services.AddScoped<IEventInbox<TRequest>>(
            provider => new EventInbox<TContext, TRequest>(
                provider,
                provider.GetRequiredService<InboxScope<TContext>>(),
                subscription,
                eventName,
                provider.GetRequiredService<IOptions<InboxOptions>>(),
                provider.GetRequiredService<ILogger<EventInbox<TContext, TRequest>>>()
            )
        );
        return services;
    }

    // No event has its key.
    private static CheckRow CreateCheckRow()
    {
        var message = InboxMessage.Create("LaunchPad", "Check", null, Guid.NewGuid().ToString(), DateTimeOffset.UnixEpoch);
        return new(message, (context, cancellationToken) => context.Set<InboxMessage>().IgnoreQueryFilters().AnyAsync(other => other.Key == message.Key, cancellationToken));
    }
}

/// <summary>An event of a subscription that has an inbox.</summary>
internal sealed record InboxRoute(Type Request, string Subscription);
