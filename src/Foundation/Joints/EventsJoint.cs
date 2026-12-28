using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Events;

namespace Rocket.Surgery.LaunchPad.Foundation.Joints;

/// <summary>
///     A joint that registers the <see cref="IEventPublisher" />, so any code can publish an event whether or not an event host lists it.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>The event hosts themselves are registered by the <c>LaunchPadEventHostsJoint</c> template, in each project that declares them.</remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Core)]
public class EventsJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLaunchPadEvents();
    }
}
