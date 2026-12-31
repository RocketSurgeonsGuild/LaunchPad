using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Rocket.Surgery.LaunchPad.Foundation;

namespace Rocket.Surgery.LaunchPad.Authorization.Joints;

/// <summary>
///     Registers what <see cref="AuthorizationCheck" /> needs, ASP.NET Core's authorization services, the <see cref="IIdempotencyScope" /> that
///     keeps the stored answers of callers apart, and the self test that runs when the host starts. Without it every request fails.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     It registers no <see cref="ICallerProvider" />, which <see cref="CallerProviderJoint" /> does where nothing else has. An application's own
///     <see cref="IIdempotencyScope" /> is kept, and LaunchPad's default one for ASP.NET Core comes after this joint and finds one registered.
/// </remarks>
/// <seealso cref="IServiceJoint" />
[PublicAPI]
[DovetailExport]
[DovetailCategory(DovetailCategory.Application)]
public sealed class AuthorizationJoint : IServiceJoint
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
        services.TryAddSingleton<IIdempotencyScope, CallerIdempotencyScope>();
        // Hosted services start in the order they are registered in, and this one comes before the application's own.
        if (services.All(service => service.ImplementationType != typeof(AuthorizationSelfTest))) services.Insert(0, ServiceDescriptor.Singleton<IHostedService, AuthorizationSelfTest>());
    }
}
