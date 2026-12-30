using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.AzureFunctions.Events;
using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.AzureFunctions.Joints;

/// <summary>
///     Leaves sending the outbox and cleaning the inbox to the <see cref="OutboxTimer" />: Azure Functions may stop an application while no function runs, so its
///     background services can't be relied on.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>An application that is always on can set <see cref="OutboxOptions.SendInBackground" /> and <see cref="InboxOptions.CleanInBackground" /> to have both.</remarks>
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

        // First, so that it is a default: what the application configures runs after it, also when it did so before the joints ran.
        services.Insert(
            0,
            ServiceDescriptor.Singleton<IConfigureOptions<OutboxOptions>>(
                new ConfigureNamedOptions<OutboxOptions>(Options.DefaultName, options => options.SendInBackground = false)
            )
        );
        services.Insert(
            0,
            ServiceDescriptor.Singleton<IConfigureOptions<InboxOptions>>(
                new ConfigureNamedOptions<InboxOptions>(Options.DefaultName, options => options.CleanInBackground = false)
            )
        );
    }
}
