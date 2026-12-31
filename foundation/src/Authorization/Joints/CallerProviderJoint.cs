using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Rocket.Surgery.LaunchPad.Authorization.Joints;

/// <summary>
///     Registers an <see cref="ICallerProvider" /> that knows only whom a scope was given, such as a service identity, where neither the application nor
///     LaunchPad's package for ASP.NET Core registered one.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     It runs after every joint that doesn't say when it runs, so that an application can add its own provider only where there is none, as a
///     library does, and still have it used.
/// </remarks>
/// <seealso cref="IServiceJoint" />
/// <seealso cref="AuthorizationJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class CallerProviderJoint : IServiceJoint
{
    /// <summary>Runs after every joint that doesn't say when it runs.</summary>
    public int Priority => int.MaxValue;

    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<ICallerProvider, GivenCallerProvider>();
    }
}
