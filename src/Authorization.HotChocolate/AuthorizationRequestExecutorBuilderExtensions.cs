using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;

using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization.HotChocolate;

/// <summary>
///     Hands the caller of a GraphQL operation to its fields.
/// </summary>
[PublicAPI]
public static class AuthorizationRequestExecutorBuilderExtensions
{
    private const string Key = "Rocket.Surgery.LaunchPad.Authorization.OperationCaller";

    /// <summary>
    ///     Sends the requests of each operation as its caller, also those of an operation over a WebSocket and of a subscription's events. The
    ///     package's joint calls it for the application's default schema. An application calls it for each other schema it has.
    /// </summary>
    /// <remarks>
    ///     Without it, a field has a caller only where Hot Chocolate runs the operation in a service scope that has one, such as that of an HTTP
    ///     request.
    /// </remarks>
    /// <param name="builder">The builder of the schema.</param>
    /// <returns>The builder.</returns>
    public static IRequestExecutorBuilder UseOperationCaller(this IRequestExecutorBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder
              .TryAddTypeInterceptor<EventScopeInterceptor>()
              .UseRequest(
                   static next => async context =>
                   {
                       await OperationCaller.BeginAsync(context).ConfigureAwait(false);
                       await next(context).ConfigureAwait(false);
                   },
                   Key,
                   before: WellKnownRequestMiddleware.OperationExecutionMiddleware
               );
    }
}
