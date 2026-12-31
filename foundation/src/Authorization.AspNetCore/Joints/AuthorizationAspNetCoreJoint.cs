using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Rocket.Surgery.LaunchPad.Authorization.Joints;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore.Joints;

/// <summary>
///     Registers who the caller is in an HTTP request, a Blazor Server session and a call to a SignalR hub, and what refuses a call at an endpoint
///     with <see cref="RequireAccessOfAttribute{TRequest}" />.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     An application's own <see cref="ICallerProvider" /> and <see cref="IAuthorizationMiddlewareResultHandler" /> are kept.
/// </remarks>
/// <seealso cref="IServiceJoint" />
/// <seealso cref="AuthorizationJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<AuthorizationJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class AuthorizationAspNetCoreJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddHttpContextAccessor();
        services.TryAddScoped<ScopeCallerProvider>();
        services.TryAddScoped<ITransportCaller>(static provider => provider.GetRequiredService<ScopeCallerProvider>());
        services.TryAddScoped<ICallerProvider>(static provider => provider.GetRequiredService<ScopeCallerProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<CircuitHandler, SessionCircuitHandler>());

        // What UseAuthorization() needs, which AddAuthorizationCore() leaves out. Transient, as a singleton may ask for IAuthorizationService.
        services.AddAuthorization();
        services.TryAddEnumerable(ServiceDescriptor.Transient<IAuthorizationHandler, AccessRequirementHandler>());
        services.TryAddEnumerable(ServiceDescriptor.Singleton<MatcherPolicy, EndpointGuardPolicy>());
        // In place of ASP.NET Core's own only, which it calls.
        if (services.LastOrDefault(static it => it.ServiceType == typeof(IAuthorizationMiddlewareResultHandler)) is { ImplementationType: { } handler } original
         && handler == typeof(AuthorizationMiddlewareResultHandler))
        {
            services[services.IndexOf(original)] = ServiceDescriptor.Singleton<IAuthorizationMiddlewareResultHandler, AccessResultHandler>();
        }

        // Before the application's own: its hub filters may send requests, and its startup filters may map endpoints.
        if (services.Any(static it => it.ImplementationType == typeof(HubCallerFilterSetup))) return;
        services.Insert(0, ServiceDescriptor.Singleton<IConfigureOptions<HubOptions>, HubCallerFilterSetup>());
        services.Insert(0, ServiceDescriptor.Singleton<IStartupFilter, EndpointGuardCheck>());
    }

    private sealed class HubCallerFilterSetup : IConfigureOptions<HubOptions>
    {
        public void Configure(HubOptions options) => options.AddFilter(new HubCallerFilter());
    }
}
