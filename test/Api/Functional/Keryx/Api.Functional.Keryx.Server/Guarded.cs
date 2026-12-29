using System.Security.Claims;
using System.Text.Encodings.Web;
using Api.Functional.Keryx.Contracts;
using Api.Functional.Keryx.Server.ProtoFirst;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rocket.Surgery.LaunchPad.Api;
namespace Api.Functional.Keryx.Server;

/// <summary>
///     A server whose operations carry each of the authorization settings of <c>[Operation&lt;T&gt;]</c>, the same on every transport: the
///     Guarded* hosts below.
/// </summary>
public static class GuardedApp
{
    /// <summary>The default scheme: the caller is whoever has an <c>X-Roles</c> header, in the roles it lists.</summary>
    public const string RolesHeader = "X-Roles";

    /// <summary>The <c>Badge</c> scheme, which no default names: a caller with this header is authenticated only where an operation asks for it.</summary>
    public const string BadgeHeader = "X-Badge";

    /// <summary>
    ///     Starts the guarded hosts of one transport. With <paramref name="fallback" />, an endpoint that says nothing about authorization asks
    ///     for an authenticated user, so only one that allows anonymous callers answers them.
    /// </summary>
    public static async Task<WebApplication> StartAsync(GuardedTransport transport, bool fallback = false)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<RocketStore>();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, ServerJsonContext.Default));
        builder.Services.AddKeryx();
        builder.Services.AddAuthentication("Roles")
               .AddScheme<HeaderOptions, HeaderHandler>("Roles", options => options.Header = RolesHeader)
               .AddScheme<HeaderOptions, HeaderHandler>("Badge", options => options.Header = BadgeHeader);
        var authorization = builder.Services.AddAuthorizationBuilder()
                                   .AddPolicy("crew", policy => policy.RequireRole("crew"))
                                   .AddPolicy("night", policy => policy.RequireRole("night"));
        if (fallback) authorization.AddFallbackPolicy("fallback", policy => policy.RequireAuthenticatedUser());
        switch (transport)
        {
            case GuardedTransport.MinimalApi: break;
            case GuardedTransport.Controller:
                builder.Services.AddControllers()
                       .AddApplicationPart(typeof(GuardedApp).Assembly)
                       .ConfigureApplicationPartManager(parts => parts.FeatureProviders.Add(new OnlyGuardedControllers()));
                break;
            case GuardedTransport.Grpc: ProtoBuf.Grpc.Server.ServicesExtensions.AddCodeFirstGrpc(builder.Services); break;
            case GuardedTransport.ProtoFirstGrpc: builder.Services.AddGrpc(); break;
            case GuardedTransport.GraphQL:
                builder.Services.AddGraphQLServer()
                       .AddAuthorization()
                       .AddQueryType(d => d.Name("Query").Field("ping").Resolve("pong"))
                       .AddMutationType()
                       .AddGuardedRocketsMutations();
                break;
            default: throw new ArgumentOutOfRangeException(nameof(transport), transport, null);
        }

        // WebApplication adds the authentication and authorization middleware itself, as their services are registered.
        var app = builder.Build();
        switch (transport)
        {
            case GuardedTransport.MinimalApi: app.MapGuardedRocketsEndpoints(); break;
            case GuardedTransport.Controller: app.MapControllers(); break;
            case GuardedTransport.Grpc: app.MapGuardedRocketsService(); break;
            case GuardedTransport.ProtoFirstGrpc:
                app.MapProtoGuardedRocketsService();
                app.MapProtoGuardedLaunchesService();
                break;
            case GuardedTransport.GraphQL: app.MapGraphQL().AllowAnonymous(); break;
            default: throw new ArgumentOutOfRangeException(nameof(transport), transport, null);
        }

        await app.StartAsync();
        return app;
    }

    private sealed class OnlyGuardedControllers : Microsoft.AspNetCore.Mvc.ApplicationParts.IApplicationFeatureProvider<Microsoft.AspNetCore.Mvc.Controllers.ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<Microsoft.AspNetCore.Mvc.ApplicationParts.ApplicationPart> parts, Microsoft.AspNetCore.Mvc.Controllers.ControllerFeature feature)
        {
            foreach (var controller in feature.Controllers.Where(c => c.AsType() != typeof(GuardedRocketsController)).ToArray()) feature.Controllers.Remove(controller);
        }
    }

    private sealed class HeaderOptions : AuthenticationSchemeOptions
    {
        public string Header { get; set; } = "";
    }

    // The caller is in the roles its header lists.
    private sealed class HeaderHandler(IOptionsMonitor<HeaderOptions> options, ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<HeaderOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(
                Request.Headers[Options.Header] is [{ } roles]
                    ? AuthenticateResult.Success(new(new(new ClaimsIdentity(roles.Split(',').Select(role => new Claim(ClaimTypes.Role, role)), Scheme.Name)), Scheme.Name))
                    : AuthenticateResult.NoResult()
            );
    }
}

// GetRocket: anyone. ListRockets: both policies. CreateRocket: either role. EditRocket: a policy, a role and a scheme at once. DeleteRocket: any
// caller the Badge scheme knows. LaunchRocket and ListLaunches answer unions, which the generators write in their own way.
[OperationHost(Group = "guarded")]
[Operation<GetRocket.Request>(Route = "{id}", AllowAnonymous = true)]
[Operation<ListRockets.Request>(Route = "all", Policy = ["crew", "night"])]
[Operation<CreateRocket.Request>(Route = "new", Roles = ["pilot", "engineer"])]
[Operation<EditRocket.Request>(Route = "{id}", Policy = ["crew"], Roles = ["pilot"], AuthenticationSchemes = ["Badge"])]
[Operation<DeleteRocket.Request>(Route = "{id}", AuthenticationSchemes = ["Badge"])]
[Operation<LaunchRocket.Request>(Route = "{id}/launch", Policy = ["crew"])]
[Operation<ListLaunches.Request>(Route = "launches", Policy = ["crew"])]
public static partial class GuardedRocketsEndpoints;

[OperationHost(Group = "guarded")]
[Operation<GetRocket.Request>(Route = "{id}", AllowAnonymous = true)]
[Operation<ListRockets.Request>(Route = "all", Policy = ["crew", "night"])]
[Operation<CreateRocket.Request>(Route = "new", Roles = ["pilot", "engineer"])]
[Operation<EditRocket.Request>(Route = "{id}", Policy = ["crew"], Roles = ["pilot"], AuthenticationSchemes = ["Badge"])]
[Operation<DeleteRocket.Request>(Route = "{id}", AuthenticationSchemes = ["Badge"])]
[Operation<LaunchRocket.Request>(Route = "{id}/launch", Policy = ["crew"])]
[Operation<ListLaunches.Request>(Route = "launches", Policy = ["crew"])]
public partial class GuardedRocketsController;

[Operation<GetRocket.Request>(AllowAnonymous = true)]
[Operation<ListRockets.Request>(Policy = ["crew", "night"])]
[Operation<CreateRocket.Request>(Roles = ["pilot", "engineer"])]
[Operation<EditRocket.Request>(Policy = ["crew"], Roles = ["pilot"], AuthenticationSchemes = ["Badge"])]
[Operation<DeleteRocket.Request>(AuthenticationSchemes = ["Badge"])]
[Operation<LaunchRocket.Request>(Policy = ["crew"])]
[Operation<ListLaunches.Request>(Policy = ["crew"])]
public partial class GuardedRocketsService;

// A field of the Mutation type is declared once in a server, so these have names of their own.
[Operation<CreateRocket.Request>(Name = "createGuardedRocket", Roles = ["pilot", "engineer"])]
[Operation<EditRocket.Request>(Name = "editGuardedRocket", Policy = ["crew", "night"])]
[Operation<DeleteRocket.Request>(Name = "deleteGuardedRocket", AllowAnonymous = true)]
[Operation<LaunchRocket.Request>(Name = "launchGuardedRocket", Policy = ["crew"])]
public partial class GuardedRocketsMutations;
