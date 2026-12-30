using System.Security.Claims;

using Rocket.Surgery.LaunchPad.Authorization;
using Rocket.Surgery.LaunchPad.Foundation;

namespace Authorization.Tests;

/// <summary>An application's own caller: whoever the test says, for this service scope.</summary>
public sealed class ScopeCaller : ICallerProvider
{
    public ClaimsPrincipal? User { get; set; }
    public int Asked { get; private set; }

    public ValueTask<ClaimsPrincipal?> GetCallerAsync(CancellationToken cancellationToken)
    {
        Asked++;
        return new(User);
    }
}

/// <summary>What the receiving package will keep for each delivery.</summary>
public sealed class Deliveries : IDeliveries
{
    public IDeliveredRequest? Delivered { get; set; }
}

public static class Callers
{
    public static ClaimsPrincipal Named(string name, params (string Type, string Value)[] claims) =>
        new(Identity(name, claims));

    public static ClaimsPrincipal WithScopes(string scopes) => Named("alice", ("scope", scopes));

    public static ClaimsIdentity Identity(string name, params (string Type, string Value)[] claims) =>
        new([new(ClaimTypes.Name, name), new(ClaimTypes.NameIdentifier, $"{name}-id"), .. claims.Select(claim => new Claim(claim.Type, claim.Value))], "Test");

    public static ClaimsPrincipal Anonymous(params (string Type, string Value)[] claims) => new(new ClaimsIdentity(claims.Select(claim => new Claim(claim.Type, claim.Value))));

    /// <summary>Whom the check handed on to the code that asks.</summary>
    public static string HandedOn() => HandedOnCaller.Current is { } current ? current.Caller?.Identity?.Name ?? "nobody" : "no check ran";
}
