using System.Collections.Concurrent;
using Api.Aot.Application;
using Api.Aot.Contracts;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddSingleton(new ConcurrentDictionary<Guid, RocketModel>());
var app = await builder.ConfigureDovetail();
app.MapRocketsEndpoints();
app.MapRocketEvents();
app.MapGroup("/tenants/{tenant}").MapTenantEvents();
app.MapRocketUpdates();
await app.RunAsync();

namespace Api.Aot.Application
{
    [Operation<GetRocket.Request>]
    [Operation<CreateRocket.Request>]
    public static partial class RocketsEndpoints;

    /// <summary>What happens to the rockets.</summary>
    [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
    [Sends<RocketAdded>]
    [Sends<RocketFate>]
    [Sends<RocketReviewed>]
    public static partial class RocketEvents;

    /// <summary>What a customer hears of.</summary>
    [EventHost(EventTransport.ServerSentEvents, AllowAnonymous = true)]
    [Sends<RocketAdded>(Audience = ApiAudience.Public, Version = "2")]
    public static partial class TenantEvents;

    /// <summary>The rockets, over the other transport.</summary>
    [EventHost(EventTransport.SignalR, AllowAnonymous = true)]
    [Sends<RocketAdded>]
    public static partial class RocketUpdates;
}
