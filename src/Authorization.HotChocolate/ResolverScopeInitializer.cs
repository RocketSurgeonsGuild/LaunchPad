using HotChocolate.Resolvers;

using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate;

/// <summary>
///     Gives the service scope Hot Chocolate opens for a resolver the caller of its operation. In a schema that doesn't know the operation's caller
///     it is that of the scope the resolver's was opened from.
/// </summary>
internal sealed class ResolverScopeInitializer : IServiceScopeInitializer
{
    public void Initialize(IMiddlewareContext context, IServiceProvider requestScope, IServiceProvider resolverScope)
    {
        if (OperationCaller.Of(context) is not { } operation)
        {
            resolverScope.GetRequiredService<AccessGuard>().TryGive(requestScope.GetRequiredService<AccessGuard>().CallerAsync);
            return;
        }

        operation.GiveTo(resolverScope);
        // The scope of a subscription's event, whose data loaders take their services from it.
        operation.GiveTo(requestScope);
    }
}
