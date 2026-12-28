using Microsoft.EntityFrameworkCore;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

/// <summary>
///     Adds the outbox to a model.
/// </summary>
[PublicAPI]
public static class EventsModelBuilderExtensions
{
    /// <summary>
    ///     Adds the outbox and its lease to the model. The registration of an event host does it for the host's <see cref="DbContext" />, so an
    ///     application calls it in <c>OnModelCreating</c> only for a context that is made without its services, such as one an
    ///     <c>IDesignTimeDbContextFactory</c> makes for migrations. Doing both changes nothing.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <returns>The model builder.</returns>
    public static ModelBuilder AddLaunchPadEvents(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        // Everything about them is said by the attributes of the types.
        modelBuilder.Entity<OutboxMessage>();
        modelBuilder.Entity<OutboxLease>();
        return modelBuilder;
    }
}
