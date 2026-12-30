using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;

namespace Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

/// <summary>
///     Marks the service scope SignalR opens for a call to a hub, whose caller is the user of the connection.
/// </summary>
/// <remarks>
///     SignalR calls no filter for <see cref="Hub.OnAuthenticationRefreshedAsync" />, so that method has no caller.
/// </remarks>
internal sealed class HubCallerFilter : IHubFilter
{
    public ValueTask<object?> InvokeMethodAsync(HubInvocationContext invocationContext, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        Mark(invocationContext.ServiceProvider, invocationContext.Context);
        return next(invocationContext);
    }

    public Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
    {
        Mark(context.ServiceProvider, context.Context);
        return next(context);
    }

    public Task OnDisconnectedAsync(HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next)
    {
        Mark(context.ServiceProvider, context.Context);
        return next(context, exception);
    }

    private static void Mark(IServiceProvider call, HubCallerContext connection) => call.GetRequiredService<ScopeCallerProvider>().IsHubCall(connection);
}
