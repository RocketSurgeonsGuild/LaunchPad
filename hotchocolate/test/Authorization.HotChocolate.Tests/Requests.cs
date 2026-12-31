using HotChocolate.Subscriptions;

using Keryx;

using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.HotChocolate.Tests;

public sealed record Launch(string By);

public readonly union Result(Launch, Unauthorized, Forbidden);

/// <summary>Any signed-in user, who is told their name.</summary>
public static partial class WhoAmI
{
    [RequireSignedIn]
    public sealed record Request(string Rocket = "Falcon") : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

public static partial class LaunchRocket
{
    [RequireScope("rockets:write")]
    public sealed record Request(string Rocket = "Falcon") : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>One of several scopes, beside one that is always needed.</summary>
public static partial class OpenLog
{
    [RequireAnyScope("logs:read", "logs:admin")]
    [RequireScope("rockets:read")]
    public sealed record Request(string Rocket = "Falcon") : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>A policy, which publishes no scope.</summary>
public static partial class AbortLaunch
{
    [RequirePolicy("Director")]
    public sealed record Request(string Rocket = "Falcon") : IRequest<Result>;

    private static async ValueTask<Result> Handle(Request request, ICallerProvider provider, CancellationToken cancellationToken) => await Caller.Of(provider, cancellationToken);
}

/// <summary>Has no response, so a refusal is thrown.</summary>
public static partial class ScrubLaunch
{
    [RequireScope("rockets:write")]
    public sealed record Request(string Rocket = "Falcon") : IRequest;

    private static void Handle(Request request) { }
}

/// <summary>Tells everyone who listens. Anyone may send it, signed in or not.</summary>
public static partial class Announce
{
    [AllowAnonymousRequest]
    public sealed record Request(string Text) : IRequest<Launch>;

    private static async ValueTask<Launch> Handle(Request request, ITopicEventSender events, ICallerProvider provider, CancellationToken cancellationToken)
    {
        await events.SendAsync(nameof(Subscription.News), request.Text, cancellationToken);
        return await Caller.Of(provider, cancellationToken);
    }
}

/// <summary>Whether nothing says who sent it, which is not the same as nobody: a request with an idempotency key is refused then.</summary>
public static partial class IsCallerUnknown
{
    [AllowAnonymousRequest]
    public sealed record Request(string Rocket = "Falcon") : IRequest<Launch>;

    private static Launch Handle(Request request) => new(HandedOnCaller.Current is { IsUnknown: true } ? "unknown" : "known");
}

/// <summary>Whom the check used, and whom a service asks who asks LaunchPad for the caller.</summary>
public static class Caller
{
    public static async ValueTask<Launch> Of(ICallerProvider provider, CancellationToken cancellationToken)
    {
        var used = HandedOnCaller.Current?.Caller?.Identity?.Name ?? "nobody";
        var asked = ( await provider.GetCallerAsync(cancellationToken) )?.Identity?.Name ?? "nobody";
        return new(used == asked ? used : $"{used}, but the provider says {asked}");
    }
}

[OperationHost]
[Operation<WhoAmI.Request>]
[Operation<LaunchRocket.Request>]
[Operation<OpenLog.Request>]
[Operation<AbortLaunch.Request>]
[Operation<ScrubLaunch.Request>]
[Operation<Announce.Request>]
[Operation<IsCallerUnknown.Request>]
public sealed partial class LaunchesMutations;
