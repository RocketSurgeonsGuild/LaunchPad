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
///     <para>
///         Nothing here reads the <c>HttpContext</c> that happens to be around: that of a subscription's event can be somebody else's, whose request
///         raised it.
///     </para>
///     <para>
///         A scope has the caller only while its operation runs. Hot Chocolate keeps the resolver classes it makes, for everybody, with the services
///         of the operation that came first. Without that, a class that takes the mediator in its constructor would send everybody's requests as the
///         user of that operation.
///     </para>
/// </remarks>
internal sealed class OperationCaller
{
    private static readonly AsyncLocal<OperationCaller?> Running = new();

    private readonly AccessGuard _operation;
    // The operation whose code executed this one, which goes on meanwhile. This one may run in a scope of it.
    private readonly OperationCaller? _outer;

    private OperationCaller(AccessGuard operation, OperationCaller? outer) => (_operation, _outer) = (operation, outer);

    private bool IsRunning
    {
        get
        {
            for (var running = Running.Value; running is { }; running = running._outer)
            {
                if (ReferenceEquals(running._operation, _operation)) return true;
            }

            return false;
        }
    }

    /// <summary>
    ///     Runs an operation with its caller. Where Hot Chocolate opened the operation's scope, LaunchPad's <see cref="ICallerProvider" /> is told
    ///     the user Hot Chocolate put on the GraphQL request, who opened the WebSocket. An application's own is asked as everywhere, and whom it
    ///     names is the caller, or nobody.
    /// </summary>
    public static async ValueTask RunAsync(RequestContext context, RequestDelegate next)
    {
        var scope = context.RequestServices.GetRequiredService<AccessGuard>();
        var request = context.Request.Features;
        var operation = new OperationCaller(scope, Running.Value);
        // Hot Chocolate's socket interceptor says with this feature what to open the scope with. An operation that code runs in a scope of its
        // own has the caller of that scope, whoever else the request names.
        if (request.Get<IServiceScopeFactory>() is { })
        {
            if (context.RequestServices.GetService<ITransportCaller>() is { } transport) transport.Is(User);
            // Without LaunchPad's provider or another there is nobody to ask. One that is registered is asked, also if it turns out to be null.
            else if (!IsRegistered(context.RequestServices)) scope.TryGive(User);
        }

        context.Features.Set(operation);
        // For what this method calls, and no longer.
        operation.Enter();
        await next(context).ConfigureAwait(false);

        // Nobody signed in for the connection says nothing of the operation, whose user the application may keep elsewhere.
        ValueTask<ClaimsPrincipal?> User(CancellationToken _) =>
            new(operation.IsRunning && request.Get<ClaimsPrincipal>() is { } user && CallerClaims.IsSignedIn(user) ? user : null);
    }

    private static bool IsRegistered(IServiceProvider services) =>
        services.GetService<IServiceProviderIsService>()?.IsService(typeof(ICallerProvider)) ?? services.GetService<ICallerProvider>() is { };

    /// <summary>
    ///     The caller of the operation a field belongs to, or null in a schema without <see cref="AuthorizationRequestExecutorBuilderExtensions" />.
    /// </summary>
    public static OperationCaller? Of(IResolverContext context) => context.Features.Get<OperationCaller>();

    /// <inheritdoc cref="Of(IResolverContext)" />
    public static OperationCaller? Of(RequestContext context) => context.Features.Get<OperationCaller>();

    /// <summary>
    ///     Says that the code the calling asynchronous method runs from now on is the operation's.
    /// </summary>
    public void Enter() => Running.Value = this;

    /// <summary>
    ///     Gives the caller to a scope Hot Chocolate opened for the operation.
    /// </summary>
    public void GiveTo(IServiceProvider services)
    {
        var scope = services.GetRequiredService<AccessGuard>();
        // The operation's own scope would ask itself without end.
        if (!ReferenceEquals(scope, _operation)) scope.TryGive(cancellationToken => IsRunning ? _operation.AskAsync(cancellationToken) : default);
    }
}
