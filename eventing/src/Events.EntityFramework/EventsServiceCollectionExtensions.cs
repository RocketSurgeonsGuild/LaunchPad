using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

/// <summary>
///     Registers what the outbox and the inbox of a context share.
/// </summary>
internal static class EventsServiceCollectionExtensions
{
    /// <summary>
    ///     Adds what checks a context's database. A context with both an outbox and an inbox needs it once, with the row of either.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="createRow">Makes a row that no other check has.</param>
    internal static void AddEventsDatabase<TContext>(this IServiceCollection services, Func<CheckRow> createRow)
        where TContext : DbContext
    {
        if (services.Any(service => service.ServiceType == typeof(EventsDatabase<TContext>))) return;

        services.AddOptions();
        services.AddSingleton(provider => ActivatorUtilities.CreateInstance<EventsDatabase<TContext>>(provider, createRow));
    }
}
