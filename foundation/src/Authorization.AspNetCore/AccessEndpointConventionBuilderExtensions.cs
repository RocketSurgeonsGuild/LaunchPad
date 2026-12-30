using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Puts the access rules of a request on an endpoint.
/// </summary>
[PublicAPI]
public static class AccessEndpointConventionBuilderExtensions
{
    /// <summary>
    ///     Lets a caller use the endpoint only when they may send a request of this type, as <see cref="RequireAccessOfAttribute{TRequest}" /> does.
    /// </summary>
    /// <param name="builder">The endpoint.</param>
    /// <typeparam name="TRequest">The request.</typeparam>
    /// <returns>The endpoint.</returns>
    public static RouteHandlerBuilder RequireAccessOf<TRequest>(this RouteHandlerBuilder builder) => builder.WithMetadata(new RequireAccessOfAttribute<TRequest>());

    /// <summary>
    ///     Lets a caller use the endpoints of the group only when they may send a request of this type, as
    ///     <see cref="RequireAccessOfAttribute{TRequest}" /> does.
    /// </summary>
    /// <param name="builder">The group.</param>
    /// <typeparam name="TRequest">The request.</typeparam>
    /// <returns>The group.</returns>
    public static RouteGroupBuilder RequireAccessOf<TRequest>(this RouteGroupBuilder builder) => builder.WithMetadata(new RequireAccessOfAttribute<TRequest>());

    /// <summary>
    ///     Lets a caller use what was mapped, all of a gRPC service or a SignalR hub for example, only when they may send a request of this type, as
    ///     <see cref="RequireAccessOfAttribute{TRequest}" /> does.
    /// </summary>
    /// <param name="builder">What was mapped.</param>
    /// <typeparam name="TRequest">The request.</typeparam>
    /// <returns>What was mapped.</returns>
    public static IEndpointConventionBuilder RequireAccessOf<TRequest>(this IEndpointConventionBuilder builder) => builder.WithMetadata(new RequireAccessOfAttribute<TRequest>());
}
