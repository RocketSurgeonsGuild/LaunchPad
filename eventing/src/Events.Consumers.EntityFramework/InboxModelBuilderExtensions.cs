using Microsoft.EntityFrameworkCore;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.EntityFramework;

/// <summary>
///     Adds the inbox to a model.
/// </summary>
[PublicAPI]
public static class InboxModelBuilderExtensions
{
    /// <summary>
    ///     Adds the inbox to the model. A context whose event hosts send events has an outbox too, which <c>AddLaunchPadEvents</c> of
    ///     <c>Rocket.Surgery.LaunchPad.Events.Producers.EntityFramework</c> adds. The registration of an event host that receives does it for the
    ///     host's <see cref="DbContext" />, so an application calls it in <c>OnModelCreating</c> only for a context that is made without its
    ///     joints, such as one an <c>IDesignTimeDbContextFactory</c> in a library makes for migrations, or to keep the table while no event host
    ///     uses it. Doing both changes nothing. Call it after a loop over all properties that changes how each <see cref="DateTimeOffset" /> is stored.
    /// </summary>
    /// <param name="modelBuilder">The model builder.</param>
    /// <returns>The model builder.</returns>
    public static ModelBuilder AddLaunchPadInbox(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        InboxModel.Table.AddTo(modelBuilder);
        return modelBuilder;
    }
}
