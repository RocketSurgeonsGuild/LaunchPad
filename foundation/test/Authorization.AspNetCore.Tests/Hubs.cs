using System.Runtime.CompilerServices;

using Keryx;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

namespace Authorization.AspNetCore.Tests;

/// <summary>A hub of the application's, whose methods send requests.</summary>
public class LaunchHub(ISender sender, IServiceProvider services, KeptSenders kept, Seen seen) : Hub
{
    private string Name => Context.User?.Identity?.Name ?? "nobody";

    public override async Task OnConnectedAsync() => seen.Answer($"connected {Name}", ( await sender.Send(new WhoAmI.Request()) ).Text());

    public override async Task OnDisconnectedAsync(Exception? exception) => seen.Answer($"disconnected {Name}", ( await sender.Send(new WhoAmI.Request()) ).Text());

    public async Task<string> WhoAmI() => ( await sender.Send(new WhoAmI.Request()) ).Text();

    public async Task<string> FromItsOwnScope(bool withCaller) => ( await sender.Send(new SendsFromItsOwnScope.Request(withCaller)) ).Text();

    public async Task<string> Keep(string name)
    {
        kept.Keep(name, services);
        return ( await sender.Send(new WhoAmI.Request()) ).Text();
    }

    public async IAsyncEnumerable<string> Watch([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        for (var i = 0; i < 2; i++)
        {
            await Task.Yield();
            yield return ( await sender.Send(new WhoAmI.Request(), cancellationToken) ).Text();
        }
    }

    /// <summary>Has another connection's client answer, whose call to the server is then the other user's.</summary>
    [RequireAccessOf<LaunchRocket.Request>]
    public async Task<string> Launch() => ( await sender.Send(new LaunchRocket.Request()) ).Text();
}

/// <summary>A hub that lets anyone in.</summary>
[AllowAnonymous]
public sealed class OpenHub(ISender sender, IServiceProvider services, KeptSenders kept, Seen seen) : LaunchHub(sender, services, kept, seen);
