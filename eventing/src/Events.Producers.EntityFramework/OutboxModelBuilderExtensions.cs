using Microsoft.EntityFrameworkCore;

namespace Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework;

/// <summary>
///     Adds the outbox to a model.
/// </summary>
[PublicAPI]
public static class OutboxModelBuilderExtensions
{
    /// <summary>
    ///     Adds the outbox and its lease to the model. A context whose event hosts receive events has an inbox, which <c>AddLaunchPadInbox</c> of
    ///     <c>Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework</c> adds. The registration of an event host that sends does it for the
    ///     host's <see cref="DbContext" />, so an application calls it in <c>OnModelCreating</c> only for a context that is made without its
    ///     joints, such as one an <c>IDesignTimeDbContextFactory</c> in a library makes for migrations; one in an application applies them with a
    ///     <c>JointDbContextOptionsBuilder</c>. Doing both changes nothing. Call it after a loop over all properties that changes how each
    ///     <see cref="DateTimeOffset" /> is stored: it takes such a rule off the times of its tables, and can't know of one that comes later.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <returns>The model builder.</returns>
    public static ModelBuilder AddLaunchPadEvents(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        OutboxModel.Tables.AddTo(modelBuilder);
        return modelBuilder;
    }
}
