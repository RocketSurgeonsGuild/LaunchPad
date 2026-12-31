using Api.Functional.Keryx.Contracts;
using Api.Functional.Keryx.Server.ProtoFirst;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Api;
using Rocket.Surgery.LaunchPad.HotChocolate;
namespace Api.Functional.Keryx.Server;

/// <summary>A server of requests with members the server fills.</summary>
public static class SeatsApp
{
    /// <summary>The site of the application, which each request has whatever its caller sends.</summary>
    public const string Site = "Florida";

    /// <summary>Starts the host of one transport.</summary>
    public static async Task<WebApplication> StartAsync(GuardedTransport transport)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<RocketStore>();
        builder.Services.AddSingleton(new LaunchSite(Site));
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, ServerJsonContext.Default));
        builder.Services.AddKeryx();
        switch (transport)
        {
            case GuardedTransport.MinimalApi: break;
            case GuardedTransport.Controller:
                builder.Services.AddControllers()
                       .AddApplicationPart(typeof(SeatsApp).Assembly)
                       .ConfigureApplicationPartManager(parts => parts.FeatureProviders.Add(new OnlyControllers(typeof(SeatsController))));
                break;
            case GuardedTransport.Grpc: ProtoBuf.Grpc.Server.ServicesExtensions.AddCodeFirstGrpc(builder.Services); break;
            case GuardedTransport.ProtoFirstGrpc: builder.Services.AddGrpc(); break;
            case GuardedTransport.GraphQL:
                builder.Services.AddGraphQLServer().AddQueryType(d => d.Name("Query").Field("ping").Resolve("pong")).AddMutationType().AddSeatsMutations();
                break;
            default: throw new ArgumentOutOfRangeException(nameof(transport), transport, null);
        }

        var app = builder.Build();
        switch (transport)
        {
            case GuardedTransport.MinimalApi: app.MapSeatsEndpoints(); break;
            case GuardedTransport.Controller: app.MapControllers(); break;
            case GuardedTransport.Grpc: app.MapSeatsService(); break;
            case GuardedTransport.ProtoFirstGrpc: app.MapProtoSeatsService(); break;
            case GuardedTransport.GraphQL: app.MapGraphQL(); break;
            default: throw new ArgumentOutOfRangeException(nameof(transport), transport, null);
        }

        await app.StartAsync();
        return app;
    }
}

[Operation<BookSeat.Request>(Route = "book", Verb = "POST")]
[Operation<ChangeSeat.Request>(Route = "change", Verb = "PUT")]
[Operation<FindSeat.Request>(Route = "find", Verb = "GET")]
[Operation<CancelSeat.Request>(Route = "cancel", Verb = "DELETE")]
[Operation<PatchSeat.Request>(Route = "patch", Verb = "PATCH")]
public static partial class SeatsEndpoints;

[Operation<BookSeat.Request>(Route = "book", Verb = "POST")]
[Operation<ChangeSeat.Request>(Route = "change", Verb = "PUT")]
[Operation<FindSeat.Request>(Route = "find", Verb = "GET")]
[Operation<CancelSeat.Request>(Route = "cancel", Verb = "DELETE")]
[Operation<PatchSeat.Request>(Route = "patch", Verb = "PATCH")]
public partial class SeatsController;

[Operation<BookSeat.Request>]
[Operation<ChangeSeat.Request>]
[Operation<FindSeat.Request>]
[Operation<CancelSeat.Request>]
public partial class SeatsService;

[Operation<BookSeat.Request>]
[Operation<ChangeSeat.Request>]
[Operation<CancelSeat.Request>]
[Operation<PatchSeat.Request>(Input = typeof(PatchSeatInput))]
public partial class SeatsMutations;

/// <summary>What a GraphQL client patches a seat with.</summary>
public partial record PatchSeatInput : IOptionalTracking<PatchSeat.Request>
{
    public string Name { get; init; } = "";
}
