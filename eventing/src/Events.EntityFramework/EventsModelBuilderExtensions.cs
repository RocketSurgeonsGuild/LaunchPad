using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Rocket.Surgery.LaunchPad.Events.EntityFramework;

/// <summary>
///     Adds the outbox and the inbox to a model.
/// </summary>
[PublicAPI]
public static class EventsModelBuilderExtensions
{
    /// <summary>
    ///     Adds the outbox, its lease and the inbox to the model. The registration of an event host does it for the host's <see cref="DbContext" />, so an
    ///     application calls it in <c>OnModelCreating</c> only for a context that is made without its joints, such as one an
    ///     <c>IDesignTimeDbContextFactory</c> in a library makes for migrations; one in an application applies them with a
    ///     <c>JointDbContextOptionsBuilder</c>. Doing both changes nothing. Call it after
    ///     a loop over all properties that changes how each <see cref="DateTime" /> is stored: it takes such a rule off the times of its tables, and
    ///     can't know of one that comes later.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <returns>The model builder.</returns>
    public static ModelBuilder AddLaunchPadEvents(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        EventsModel.Configure(modelBuilder.GetInfrastructure());
        EventsModel.KeepTimes(modelBuilder.Model);
        return modelBuilder;
    }
}
