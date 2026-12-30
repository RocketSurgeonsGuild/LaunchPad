using System.Collections.Concurrent;
using System.Text.Json.Serialization;
using Api.Aot.Application;
using Api.Aot.Contracts;
using Keryx;
using Microsoft.AspNetCore.Mvc;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Foundation;
using Rocket.Surgery.LaunchPad.Validation;
using Rocket.Surgery.LaunchPad.Validation.Rules;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddSingleton(new ConcurrentDictionary<Guid, RocketModel>());
builder.Services.AddJsonTypeInfoResolver(PatchesJsonContext.Default);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, PatchesJsonContext.Default));
var app = await builder.ConfigureDovetail();
// A rejected request is not a failure of the server: without this the middleware logs an error for each one.
app.UseExceptionHandler(new ExceptionHandlerOptions { SuppressDiagnosticsCallback = static context => context.Exception is ValidationFailedException });
app.MapPatchesEndpoints();
app.MapRocketsEndpoints();
app.MapRocketEvents();
app.MapGroup("/tenants/{tenant}").MapTenantEvents();
app.MapRocketUpdates();
// No JSON context declares an upload or a file: LaunchPad describes them.
app.MapPost("/patches", (IFormFile file) => TypedResults.Ok(file.Length)).DisableAntiforgery();
app.MapGet("/patches", () => TypedResults.File("patch"u8.ToArray(), "image/png")).Produces<Microsoft.AspNetCore.Http.HttpResults.FileContentHttpResult>(200, "image/png");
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

    // A request that is rejected answers its failures without reflection: as the case of its response, and thrown where it has none.
    public static partial class SewPatch
    {
        [Validate]
        public sealed record Request([property: MinLength(3)] string Name) : IRequest<SewPatchResult>;

        private static SewPatchResult Handle(Request request) => new NoContent();
    }

    public static partial class BurnPatch
    {
        [Validate]
        public sealed record Request([property: MinLength(3)] string Name) : IRequest;

        private static void Handle(Request request) { }
    }

    public readonly union SewPatchResult(NoContent, UnprocessableEntity);

    [OperationHost(Group = "patches")]
    [Operation<SewPatch.Request>(Route = "sew", Verb = "POST")]
    [Operation<BurnPatch.Request>(Route = "burn", Verb = "POST")]
    public static partial class PatchesEndpoints;

    [JsonSourceGenerationOptions(System.Text.Json.JsonSerializerDefaults.Web)]
    [JsonSerializable(typeof(SewPatch.Request), TypeInfoPropertyName = "SewPatchRequest")]
    [JsonSerializable(typeof(BurnPatch.Request), TypeInfoPropertyName = "BurnPatchRequest")]
    internal sealed partial class PatchesJsonContext : JsonSerializerContext;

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
