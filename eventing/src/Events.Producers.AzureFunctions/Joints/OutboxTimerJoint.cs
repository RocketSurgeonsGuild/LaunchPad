using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Events.Producers.AzureFunctions.Joints;

/// <summary>
///     Leaves sending the outbox to the <see cref="OutboxTimer" />, and takes the background services of the outbox out of the application:
///     Azure Functions may stop an application while no function runs, so a background service can't be relied on.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public sealed class OutboxTimerJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.RemoveOutboxBackgroundServices();
    }
}
