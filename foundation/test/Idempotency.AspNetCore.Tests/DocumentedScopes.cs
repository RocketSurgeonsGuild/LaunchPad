using System.Security.Claims;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;

using Rocket.Surgery.LaunchPad.AspNetCore;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Idempotency.AspNetCore.Tests;

// The scopes in docs/src/content/docs/guides/api-generators.md, which applications copy. Change them together.

public sealed class ClientIdempotencyScope(IHttpContextAccessor accessor) : IIdempotencyScope
{
    private readonly UserIdempotencyScope _users = new(accessor);

    public IdempotencyCaller GetCaller()
    {
        var user = _users.GetCaller();
        if (!user.IsUnknown) return user;

        // One token and nothing else, which says nothing of a user: that of a client that calls for itself.
        return accessor.HttpContext?.User.Identities.Where(identity => identity.IsAuthenticated).ToArray() is [var token]
         && !token.HasClaim(claim => claim.Type is ClaimTypes.NameIdentifier or "sub")
         && token.FindFirst("client_id") is { } client
         && !string.IsNullOrWhiteSpace(client.Value)
                ? IdempotencyCaller.Named(string.Join(':', new[] { "client", client.Issuer, client.Value, token.AuthenticationType ?? "" }.Select(Uri.EscapeDataString)))
                : IdempotencyCaller.Unknown;
    }
}

public sealed class CallIdempotencyScope(IHttpContextAccessor accessor) : IIdempotencyScope
{
    private static readonly AsyncLocal<Call?> Current = new();
    private readonly UserIdempotencyScope _users = new(accessor);

    // Says who the caller is until it is disposed. Call it in the async method that makes the call.
    public static IDisposable Begin(IdempotencyCaller caller) => Current.Value = new(caller);

    public IdempotencyCaller GetCaller() => Current.Value is { } call ? call.Caller : _users.GetCaller();

    private sealed class Call(IdempotencyCaller caller) : IDisposable
    {
        public IdempotencyCaller Caller { get; private set; } = caller;

        // What the call started and left running isn't the caller's any more.
        public void Dispose() => Caller = IdempotencyCaller.Unknown;
    }
}

public sealed class IdempotencyHubFilter : IHubFilter
{
    public async ValueTask<object?> InvokeMethodAsync(HubInvocationContext context, Func<HubInvocationContext, ValueTask<object?>> next)
    {
        // The user of the connection, by the same name as in an HTTP request.
        var caller = context.Context.User is { } user ? UserIdempotencyScope.CallerOf(user) : IdempotencyCaller.Unknown;
        using (CallIdempotencyScope.Begin(caller)) return await next(context);
    }
}
