using System.Collections.Concurrent;
using Api.Aot.Application;
using Api.Aot.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddSingleton(new ConcurrentDictionary<Guid, RocketModel>());
var app = await builder.ConfigureDovetail();
app.MapRocketsEndpoints();
app.MapRocketEvents();
app.MapGroup("/tenants/{tenant}").MapTenantEvents();
app.MapRocketUpdates();
// No JSON context declares an upload or a file: LaunchPad describes them.
app.MapPost("/patches", (IFormFile file) => TypedResults.Ok(file.Length)).DisableAntiforgery();
app.MapGet("/patches", () => TypedResults.File("patch"u8.ToArray(), "image/png")).Produces<FileContentHttpResult>(200, "image/png");
// Nor the types of these parameters, which the endpoint parses.
app.MapGet(
    "/patches/{shape}",
    ([FromRoute] PatchShape shape, [AsParameters] PatchFilter filter, [FromHeader] PatchShape[] others, [FromQuery] PatchShape border = PatchShape.Square) =>
        $"{shape} {filter.Backing} {filter.Stitches} {filter.Rockets.Length} {string.Join('+', others)} {border}"
);
await app.RunAsync();

namespace Api.Aot.Application
{
    internal enum PatchShape { Round, Square }

    internal readonly record struct PatchFilter([FromQuery] PatchShape? Backing, [FromQuery] ushort Stitches, [FromQuery] Guid[] Rockets);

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
