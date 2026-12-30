using System.Security.Claims;
using System.Text.Encodings.Web;
using Api.Functional.Keryx.Contracts;
using Api.Functional.Keryx.Server.ProtoFirst;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.Resource;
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

    /// <summary>The host name the Restricted* hosts answer.</summary>
    public const string RestrictedHost = "admin.test";

    /// <summary>The <c>Badge</c> scheme, which no default names: a caller with this header is authenticated only where an operation asks for it.</summary>
    public const string BadgeHeader = "X-Badge";

    /// <summary>
    ///     Starts the guarded hosts of one transport. With <paramref name="fallback" />, an endpoint that says nothing about authorization asks
    ///     for an authenticated user, so only one that allows anonymous callers answers them. <paramref name="policy" /> is where the application
    ///     adds a policy of its own that lets everyone in, and <paramref name="defaultRole" /> a role its default policy asks for.
    /// </summary>
    public static async Task<WebApplication> StartAsync(GuardedTransport transport, bool fallback = false, GuardedPolicy policy = GuardedPolicy.None, string? defaultRole = null)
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
        if (defaultRole is { }) authorization.AddDefaultPolicy("default", policy => policy.RequireRole(defaultRole));
        builder.Services.AddRequiredScopeAuthorization();
        switch (transport)
        {
            case GuardedTransport.MinimalApi: break;
            case GuardedTransport.Controller:
                builder.Services.AddControllers()
                       .AddApplicationPart(typeof(GuardedApp).Assembly)
                       .ConfigureApplicationPartManager(parts => parts.FeatureProviders.Add(new OnlyControllers(typeof(GuardedRocketsController), typeof(RestrictedRocketsController))));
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
        IEndpointRouteBuilder endpoints = policy == GuardedPolicy.Group ? app.MapGroup("").RequireAuthorization(LetEveryoneIn) : app;
        IEndpointConventionBuilder[] mapped = transport switch
        {
            GuardedTransport.MinimalApi => [endpoints.MapGuardedRocketsEndpoints()],
            GuardedTransport.Controller => [endpoints.MapControllers()],
            GuardedTransport.Grpc => [endpoints.MapGuardedRocketsService(), endpoints.MapRestrictedRocketsService()],
            // Two services of one rpc can't be mapped beside each other: the restricted one answers another host name.
            GuardedTransport.ProtoFirstGrpc => [endpoints.MapProtoGuardedRocketsService(), endpoints.MapProtoGuardedLaunchesService(), endpoints.MapProtoRestrictedRocketsService()],
            GuardedTransport.GraphQL => [endpoints.MapGraphQL().AllowAnonymous()],
            _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, null),
        };
        if (policy == GuardedPolicy.Endpoint)
        {
            foreach (var builderOfHost in mapped) builderOfHost.RequireAuthorization(LetEveryoneIn);
        }

        await app.StartAsync();
        return app;
    }

    private static void LetEveryoneIn(AuthorizationPolicyBuilder policy) => policy.RequireAssertion(_ => true);

    private sealed class HeaderOptions : AuthenticationSchemeOptions
    {
        public string Header { get; set; } = "";
    }

    // The caller is in the roles its header lists, and has the scopes in it (scope:launch).
    private sealed class HeaderHandler(IOptionsMonitor<HeaderOptions> options, ILoggerFactory logger, UrlEncoder encoder) : AuthenticationHandler<HeaderOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(
                Request.Headers[Options.Header] is [{ } roles]
                    ? AuthenticateResult.Success(new(new(new ClaimsIdentity(roles.Split(',').Select(role => role.StartsWith("scope:", StringComparison.Ordinal) ? new Claim("scp", role["scope:".Length..]) : new Claim(ClaimTypes.Role, role)), Scheme.Name)), Scheme.Name))
                    : AuthenticateResult.NoResult()
            );
    }
}

/// <summary>Leaves the assembly's other controllers out of a server.</summary>
internal sealed class OnlyControllers(params Type[] controllers) : Microsoft.AspNetCore.Mvc.ApplicationParts.IApplicationFeatureProvider<Microsoft.AspNetCore.Mvc.Controllers.ControllerFeature>
{
    public void PopulateFeature(IEnumerable<Microsoft.AspNetCore.Mvc.ApplicationParts.ApplicationPart> parts, Microsoft.AspNetCore.Mvc.Controllers.ControllerFeature feature)
    {
        foreach (var controller in feature.Controllers.Where(c => !controllers.Contains(c.AsType())).ToArray()) feature.Controllers.Remove(controller);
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

// What says who may call and isn't ASP.NET Core's [Authorize], on the class of each host whose transport reads it: a host name and a scope are
// metadata of the endpoint, which a controller and a gRPC service get from their class, and only MVC runs filters.
[Host(GuardedApp.RestrictedHost)]
[Authorize]
[RequiredScope("launch")]
[TypeFilter(typeof(GroundedFilter))]
[OperationHost(Group = "restricted")]
[Operation<CreateRocket.Request>(Route = "new")]
public partial class RestrictedRocketsController;

// A limit on the size of a request is a filter to MVC, and metadata every endpoint has.
[Host(GuardedApp.RestrictedHost)]
[Authorize]
[RequiredScope("launch")]
[RequestSizeLimit(1_000_000)]
[OperationHost(Group = "restricted")]
[Operation<CreateRocket.Request>]
public partial class RestrictedRocketsService;

/// <summary>Keeps callers out who are in the role grounded.</summary>
internal sealed class GroundedFilter : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.IsInRole("grounded")) context.Result = new ForbidResult();
    }
}
