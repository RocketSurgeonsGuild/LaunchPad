using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Events.EntityFramework;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     Registers the outbox of event hosts.
/// </summary>
[PublicAPI]
public static class OutboxServiceCollectionExtensions
{
    /// <summary>
    ///     Keeps the events an event host sends in the outbox of <typeparamref name="TContext" />, adds the outbox to that context's model, and
    ///     registers what sends each event
    ///     (<see cref="IOutboxSender" />). The <c>Add{Host}</c> LaunchPad's analyzer writes for an event host over a broker calls it, once
    ///     for each host.
    /// </summary>
    /// <remarks>
    ///     The outbox has the name of the context's type, without its namespace: <see cref="IRefusedEvents" />, the health check and the metrics know
    ///     it by that.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="host">The event host. Its full name is stored with each event, and so is the event's name, so what is in the outbox needs them to be sent.</param>
    /// <param name="sender">Makes what sends one of the host's events. It is called once for each.</param>
    /// <typeparam name="TContext">The context the application saves its changes with.</typeparam>
    /// <returns>The service collection.</returns>
    /// <exception cref="InvalidOperationException">The host was added already, or another context of the same name has an outbox.</exception>
    public static IServiceCollection AddOutboxEvents<TContext>(this IServiceCollection services, EventHostMetadata host, Func<IServiceProvider, EventListing, IEventSender> sender)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(sender);

        var outbox = typeof(TContext).Name;
        AddOutbox<TContext>(services, outbox);
        foreach (var listing in host.Events.Where(static listing => listing.Direction is EventDirection.Send))
        {
            // The second registration would keep and send each event once more.
            if (!services.TryAddOutboxRoute(outbox, new(host.FullName, listing.Name), provider => sender(provider, listing)))
            {
                // Dovetail finds the joints of a project by its root namespace, so those of an application run twice when a library has the same one.
                throw new InvalidOperationException(
                    $"{host.FullName} was added already. Its project's joint adds it, so the application doesn't; where it is the joint that runs twice, two projects have the same RootNamespace, which Dovetail needs to be different."
                );
            }
        }

        // Lazy, as the context can have a publisher itself. A failure isn't kept: the next event asks for the context again.
        services.AddScoped<IEventOutbox>(provider => new Outbox<TContext>(new(provider.GetRequiredService<OutboxChanges<TContext>>, LazyThreadSafetyMode.PublicationOnly), host));
        return services;
    }

    // The event hosts of one context share its outbox.
    private static void AddOutbox<TContext>(IServiceCollection services, string outbox)
        where TContext : DbContext
    {
        if (services.TryAddOutbox(outbox, static provider => provider.GetRequiredService<OutboxStore<TContext>>()))
        {
            services.ConfigureDbContext<TContext>(static options => ( (IDbContextOptionsBuilderInfrastructure)options ).AddOrUpdateExtension(new OutboxOptionsExtension()));
            services.AddEventsDatabase<TContext>(CreateCheckRow);
            services.TryAddSingleton<OutboxTables>();
            services.AddSingleton<OutboxStore<TContext>>();
            services.AddScoped<OutboxChanges<TContext>>();
        }
        // Nothing would send what is in the second one.
        else if (services.All(static service => service.ServiceType != typeof(OutboxStore<TContext>)))
        {
            throw new InvalidOperationException($"{typeof(TContext)} can't have an outbox, as another DbContext named {outbox} has one, and an outbox is known by that name; rename one of the two.");
        }
    }

    // No sender reads it, as the lease has a key of its own.
    private static CheckRow CreateCheckRow()
    {
        var id = -Random.Shared.Next(2, int.MaxValue);
        return new(
            new OutboxLease { Id = id, Holder = Guid.Empty, ExpiresAt = DateTimeOffset.UnixEpoch },
            (context, cancellationToken) => context.Set<OutboxLease>().IgnoreQueryFilters().AnyAsync(lease => lease.Id == id, cancellationToken)
        );
    }
}
