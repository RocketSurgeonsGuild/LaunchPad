using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.Consumers.AzureFunctions.Joints;

/// <summary>
///     Leaves cleaning the inbox to the <see cref="InboxTimer" />, and takes the background services of the inbox out of the application:
///     Azure Functions may stop an application while no function runs, so a background service can't be relied on.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public sealed class InboxTimerJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.RemoveInboxBackgroundServices();
    }
}
