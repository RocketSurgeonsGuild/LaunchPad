using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Api.Aot.Contracts;
using Api.Aot.Server;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.Events;
using Rocket.Surgery.LaunchPad.Events.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.AzureServiceBus;
using Rocket.Surgery.LaunchPad.Events.Producers.ServerSentEvents;
using Rocket.Surgery.LaunchPad.Events.Producers.SignalR;

var builder = WebApplication.CreateSlimBuilder(args);
builder.Services.AddKeryx();
builder.Services.AddSingleton(new ConcurrentDictionary<Guid, RocketModel>());
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, RocketsJsonContext.Default));
// This server applies no joints, so it registers its event hosts itself.
builder.Services.AddRocketEvents();
builder.Services.AddRocketUpdates();
builder.Services.Configure<ServerSentEventsOptions>(options => options.MaxConnectionsPerUser = 1);
builder.Services.Configure<SignalREventsOptions>(options => options.MaxConnectionsPerUser = 1);
builder.Services.AddAuthentication("Header").AddScheme<AuthenticationSchemeOptions, HeaderAuthenticationHandler>("Header", null);
builder.Services.AddAuthorizationBuilder().AddPolicy("crew", policy => policy.RequireRole("crew"));
// Where there is a namespace to send to: verify.sh starts something that looks like one.
if (builder.Configuration["ServiceBus:ConnectionString"] is { } connectionString)
{
    builder.Services.AddAzureServiceBusTopic("rocket.added");
    builder.Services.AddSingleton<IEventOutbox<RocketAdded>, NoOutbox>();
    builder.Services.AddWorkshopEvents();
    // An event that is received is read with these options, and not with those of HTTP.
    builder.Services.Configure<JsonSerializerOptions>(
        options =>
        {
            options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.TypeInfoResolverChain.Insert(0, RocketsJsonContext.Default);
        }
    );
    builder.Services.Configure<AzureServiceBusOptions>(
        options =>
        {
            options.ConnectionString = connectionString;
            options.AdministrationConnectionString = builder.Configuration["ServiceBus:AdministrationConnectionString"];
            options.CreateTopics = true;
        }
    );
}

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

    // What this server sends comes back to it, as it would from another service. The inbox needs Entity Framework Core, which has no native AOT.
    [EventHost(EventTransport.AzureServiceBus, Subscription = "workshop", Inbox = false)]
    [Receives<RocketAdded>]
    public static partial class WorkshopEvents;

    public static partial class OnRocketAdded
    {
        public sealed record Message(RocketAdded Event) : Received<RocketAdded>(Event);

        private static async ValueTask<Outcome> Handle(Message message, CancellationToken cancellationToken)
        {
            Console.WriteLine($"Building {message.Event.Name} in {Activity.Current?.TraceId}");
            // Long enough for verify.sh to stop the server in the meantime.
            if (message.Event.Name is "Slow") await Task.Delay(TimeSpan.FromSeconds(3), cancellationToken);
            return new Done();
        }
    }

    // Entity Framework Core has no native AOT support to build an outbox on, so this server sends at once, as an application that can lose an
    // event may. It is what an event host over Azure Service Bus does, but for the row in between.
    internal sealed class NoOutbox(IServiceProvider services) : IEventOutbox<RocketAdded>
    {
        private readonly AzureServiceBusEventSender _sender = AzureServiceBusEventSender.Create(services, "rocket.added");

        public async ValueTask AddAsync(PublishedEvent<RocketAdded> published, EventCommit? commit, CancellationToken cancellationToken)
        {
            await _sender.SendAsync(
                [
                    new()
                    {
                        Id = published.Id,
                        Name = "rocket.added",
                        Time = published.Time,
                        TraceParent = published.TraceParent,
                        TraceState = published.TraceState,
                        Content = JsonSerializer.SerializeToUtf8Bytes(published.Event, RocketsJsonContext.Default.RocketAdded),
                    },
                ],
                cancellationToken
            );
            // Nothing is saved that could be rolled back, so the clients of the other hosts get it now.
            commit?.Committed();
        }
    }

    // Who a client is, as it says in a header.
    internal sealed class HeaderAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Request.Headers["X-Role"] is not [{ } role]) return Task.FromResult(AuthenticateResult.NoResult());
            var identity = new ClaimsIdentity([new(ClaimTypes.Role, role)], Scheme.Name);
            if (Request.Headers["X-User"] is [{ } user]) identity.AddClaim(new("sub", user));
            var properties = new AuthenticationProperties();
            if (Request.Headers["X-Expires-In"] is [{ } seconds]) properties.ExpiresUtc = DateTimeOffset.UtcNow.AddSeconds(int.Parse(seconds, CultureInfo.InvariantCulture));
            return Task.FromResult(AuthenticateResult.Success(new(new(identity), properties, Scheme.Name)));
        }
    }
}
