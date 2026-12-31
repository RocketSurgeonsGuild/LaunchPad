using HotChocolate.Resolvers;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Rocket.Surgery.LaunchPad.Authorization.Joints;
using Rocket.Surgery.LaunchPad.HotChocolate.Joints;

namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate.Joints;

/// <summary>
///     Gives the service scopes Hot Chocolate opens the caller of their GraphQL operation: those of query resolvers, of operations over a WebSocket
///     and of a subscription's events.
///     Implements the <see cref="IServiceJoint" />
/// </summary>
/// <remarks>
///     It registers no <see cref="ICallerProvider" />. Who the user of an HTTP request is comes from
///     <c>Rocket.Surgery.LaunchPad.Authorization.AspNetCore</c>. An application's own is asked in the scope of the operation, and its answer counts for all of them.
/// </remarks>
/// <seealso cref="IServiceJoint" />
/// <seealso cref="AuthorizationJoint" />
[PublicAPI]
[DovetailExport]
[AfterJoint<AuthorizationJoint>]
[AfterJoint<GraphqlJoint>]
[DovetailCategory(DovetailCategory.Application)]
public sealed class AuthorizationHotChocolateJoint : IServiceJoint
{
    /// <inheritdoc />
    public void Register(IDovetailContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IServiceScopeInitializer, ResolverScopeInitializer>());
        context
           .GetOrAdd(() => services.AddGraphQL())
           .UseOperationCaller();
    }
}
