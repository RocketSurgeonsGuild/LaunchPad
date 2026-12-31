using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

/// <summary>
///     Registers what the outbox and the inbox of a context share.
/// </summary>
internal static class EventsServiceCollectionExtensions
{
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
        services.AddScoped<IEventTransaction, OutboxTransaction<TContext>>();
    }
}
