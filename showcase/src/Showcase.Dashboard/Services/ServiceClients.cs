using Showcase.ControlRoom.Client;
using Showcase.Dashboard.Identity;
using Showcase.Dashboard.LaunchSite;
using Showcase.Dashboard.Telemetry;

using FactoryClient = Factory.Factory.FactoryClient;

namespace Showcase.Dashboard.Services;

/// <summary>
///     The clients of the three services. Each is generated from what its service says of itself, finds the service by the name the AppHost
///     gave it (service discovery, which LaunchPad adds to every <see cref="HttpClient" />), and sends the token of the user at work.
/// </summary>
internal static class ServiceClients
{
    public static WebApplicationBuilder AddServiceClients(this WebApplicationBuilder builder)
    {
        // The launch site, over HTTP. Chirograph's joint registers ILaunchSiteClient; its address is Clients:LaunchSiteClient:BaseAddress.
        builder.Services.AddSingleton(LaunchSiteJson.Settings);
        builder.Services.Configure<LaunchSiteClientOptions>(
            static options =>
            {
                options.Authentication = LaunchSiteClientAuthentication.Bearer;
                // An option of this client and not a handler for all of them: OpenTelemetry's exporter takes its clients from the same
                // factory, and would send the user's token to the collector.
                options.TokenProvider = static (services, cancellationToken) => services.GetRequiredService<UserTokens>().GetAsync(cancellationToken);
            }
        );

        // The factory, over gRPC.
        builder.Services
               .AddGrpcClient<FactoryClient>(static options => options.Address = new("https://factory"))
               .AddHttpMessageHandler<UserTokenHandler>();

        // The control room, over GraphQL. StrawberryShake asks the factory for the client of this name.
        builder.Services.AddControlRoomClient();
        builder.Services
               .AddHttpClient(ControlRoomClient.ClientName, static client => client.BaseAddress = new("https+http://control-room/graphql"))
               .AddHttpMessageHandler<UserTokenHandler>();

        // Its stream of server-sent events, which stays open: the feed gives each request the token of its own session.
        builder.Services.AddHttpClient(
            TelemetryFeed.StreamClient,
            static client =>
            {
                client.BaseAddress = new("https+http://control-room");
                client.Timeout = Timeout.InfiniteTimeSpan;
            }
        );
        builder.Services.AddScoped<TelemetryFeed>();
        return builder;
    }
}
