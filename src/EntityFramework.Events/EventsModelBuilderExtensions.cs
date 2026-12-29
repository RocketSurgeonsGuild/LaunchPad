using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Rocket.Surgery.LaunchPad.EntityFramework.Events;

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
    ///     <c>JointDbContextOptionsBuilder</c>. Doing both changes nothing.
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
