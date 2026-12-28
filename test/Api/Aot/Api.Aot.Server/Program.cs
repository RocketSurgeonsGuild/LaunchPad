using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Api.Aot.Contracts;
using Api.Aot.Server;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddKeryx();
builder.Services.AddSingleton(new ConcurrentDictionary<Guid, RocketModel>());
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, RocketsJsonContext.Default));
// This server applies no joints, so it registers its event hosts itself.
builder.Services.AddRocketEvents();
builder.Services.AddRocketUpdates();
builder.Services.AddAuthentication("Header").AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("Header", null);
builder.Services.AddAuthorizationBuilder().AddPolicy("crew", policy => policy.RequireRole("crew"));
var app = builder.Build();
app.MapRocketsEndpoints();
app.MapRocketEvents();
app.MapRocketUpdates();
app.Run();

namespace Api.Aot.Server
{
    [Operation<GetRocket.Request>]
    [Operation<ListRockets.Request>]
    [Operation<CreateRocket.Request>]
    [Operation<EditRocket.Request>]
    [Operation<DeleteRocket.Request>]
    public static partial class RocketsEndpoints;

    [EventHost(EventTransport.ServerSentEvents, Policy = ["crew"])]
    [Sends<RocketAdded>]
    [Sends<RocketFate>]
    public static partial class RocketEvents;

    // The same events over the other transport.
    [EventHost(EventTransport.SignalR, Policy = ["crew"])]
    [Sends<RocketAdded>]
    [Sends<RocketFate>]
    public static partial class RocketUpdates;

    // Who a client is, as it says in a header.
    internal sealed class HeaderAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(
                Request.Headers["X-Role"] is [{ } role]
                    ? AuthenticateResult.Success(new(new(new ClaimsIdentity([new(ClaimTypes.Role, role)], Scheme.Name)), Scheme.Name))
                    : AuthenticateResult.NoResult()
            );
    }
}
