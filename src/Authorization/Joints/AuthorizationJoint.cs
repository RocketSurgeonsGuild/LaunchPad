using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Rocket.Surgery.LaunchPad.Authorization.Joints;

/// <summary>
///     Registers what <see cref="AuthorizationCheck" /> needs, ASP.NET Core's authorization services, and the self test that runs when the host
///     starts. Without it every request fails.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>It registers no <see cref="ICallerProvider" />: without one there is no caller.</remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public class AuthorizationJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddLogging();
        services.AddAuthorizationCore();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IAuthorizationHandler, ScopeRequirementHandler>());
        services.TryAddSingleton(static provider => new RootScope(provider));
        services.TryAddScoped<ScopeMarker>();
        services.TryAddScoped(
            static provider => new AccessGuard(
                provider,
                provider.GetRequiredService<ScopeMarker>(),
                provider.GetRequiredService<RootScope>(),
                provider.GetRequiredService<ILoggerFactory>()
            )
        );
        // Hosted services start in the order they are registered in, and this one comes before the application's own.
        if (services.All(service => service.ImplementationType != typeof(AuthorizationSelfTest))) services.Insert(0, ServiceDescriptor.Singleton<IHostedService, AuthorizationSelfTest>());
    }
}
