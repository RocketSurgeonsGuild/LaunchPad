using System.Security.Claims;

using HotChocolate.Execution;
using HotChocolate.Resolvers;

using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate;

/// <summary>
///     The caller of one GraphQL operation, which is the caller of the service scope the operation runs in. Every scope Hot Chocolate opens for
///     the operation is given it. It is a feature of the operation, which only this package can set, and is asked again for each request.
/// </summary>
/// <remarks>
///     Nothing here reads the <c>HttpContext</c> that happens to be around: that of a subscription's event can be somebody else's, whose request
///     raised it.
/// </remarks>
internal sealed class OperationCaller
{
    private readonly AccessGuard _operation;

    private OperationCaller(AccessGuard operation) => _operation = operation;

    /// <summary>
    ///     Knows the caller of an operation from now on. Where Hot Chocolate opened the operation's scope, it is the user Hot Chocolate put on the
    ///     GraphQL request, who opened the WebSocket.
    /// </summary>
    public static async ValueTask BeginAsync(RequestContext context)
    {
        var scope = context.RequestServices.GetRequiredService<AccessGuard>();
        var request = context.Request.Features;
        // Hot Chocolate's socket interceptor says with this feature what to open the scope with. An operation that code runs in a scope of its
        // own has the caller of that scope, whoever else the request names.
        if (request.Get<IServiceScopeFactory>() is { } && await scope.CallerAsync(context.RequestAborted).ConfigureAwait(false) is null)
        {
            scope.TryGive(_ => new(request.Get<ClaimsPrincipal>()));
        }

        context.Features.Set(new OperationCaller(scope));
    }

    /// <summary>
    ///     The caller of the operation a field belongs to, or null in a schema without <see cref="AuthorizationRequestExecutorBuilderExtensions" />.
    /// </summary>
    public static OperationCaller? Of(IResolverContext context) => context.Features.Get<OperationCaller>();

    /// <summary>
    ///     Gives the caller to a scope Hot Chocolate opened for the operation.
    /// </summary>
    public void GiveTo(IServiceProvider services)
    {
        var scope = services.GetRequiredService<AccessGuard>();
        // The operation's own scope would ask itself without end.
        if (!ReferenceEquals(scope, _operation)) scope.TryGive(_operation.CallerAsync);
    }
}
