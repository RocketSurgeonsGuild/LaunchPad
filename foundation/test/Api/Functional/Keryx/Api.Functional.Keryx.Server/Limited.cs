using System.Threading.RateLimiting;
using Api.Functional.Keryx.Contracts;
using Api.Functional.Keryx.Server.ProtoFirst;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Rocket.Surgery.LaunchPad.Api;
namespace Api.Functional.Keryx.Server;

/// <summary>
///     A server whose hosts say from where, how often and with which token they are called. A controller and a gRPC service say it with
///     attributes on their class. Those do nothing on a Minimal API or a GraphQL host, nor does the one that asks for a token on a gRPC service
///     (LPAD1058), so there the application says what the error tells it to.
/// </summary>
public static class LimitedApp
{
    /// <summary>The CORS policy of the origin <see cref="Partner" />.</summary>
    public const string Partners = "partners";

    /// <summary>The origin of <see cref="Partners" />.</summary>
    public const string Partner = "https://partners.test";

    /// <summary>The rate limiting policy that lets one request in.</summary>
    public const string Once = "once";

    /// <summary>Starts the host of one transport that says <paramref name="limit" />.</summary>
    public static async Task<WebApplication> StartAsync(GuardedTransport transport, GuardedLimit limit)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<RocketStore>();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.TypeInfoResolverChain.Insert(0, ServerJsonContext.Default));
        builder.Services.AddKeryx();
        builder.Services.AddAntiforgery();
        builder.Services.AddCors(
            cors =>
            {
                cors.AddPolicy(Partners, policy => policy.WithOrigins(Partner));
                cors.AddPolicy("everyone", policy => policy.AllowAnyOrigin());
            }
        );
        builder.Services.AddRateLimiter(
            limiter =>
            {
                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                var once = new FixedWindowRateLimiterOptions { PermitLimit = 1, Window = TimeSpan.FromHours(1) };
                limiter.AddPolicy(Once, _ => RateLimitPartition.GetFixedWindowLimiter("", _ => once));
                if (limit == GuardedLimit.None) limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ => RateLimitPartition.GetFixedWindowLimiter("", _ => once));
            }
        );
        switch (transport)
        {
            case GuardedTransport.MinimalApi: break;
            case GuardedTransport.Controller:
                var controller = limit switch
                {
                    GuardedLimit.Policies => typeof(LimitedRocketsController),
                    GuardedLimit.None => typeof(UnlimitedRocketsController),
                    GuardedLimit.Token => typeof(TokenRocketsController),
                    _ => throw new ArgumentOutOfRangeException(nameof(limit), limit, null),
                };
                // The filter that checks the token is registered with the views.
                ( limit == GuardedLimit.Token ? builder.Services.AddControllersWithViews() : builder.Services.AddControllers() )
                   .AddApplicationPart(typeof(LimitedApp).Assembly)
                   .ConfigureApplicationPartManager(parts => parts.FeatureProviders.Add(new OnlyControllers(controller, typeof(AdminRocketsController))));
                break;
            case GuardedTransport.Grpc: ProtoBuf.Grpc.Server.ServicesExtensions.AddCodeFirstGrpc(builder.Services); break;
            case GuardedTransport.ProtoFirstGrpc: builder.Services.AddGrpc(); break;
            case GuardedTransport.GraphQL:
                builder.Services.AddGraphQLServer().AddQueryType(d => d.Name("Query").Field("ping").Resolve("pong")).AddMutationType().AddRocketsMutations();
                break;
            default: throw new ArgumentOutOfRangeException(nameof(transport), transport, null);
        }

        var app = builder.Build();
        app.UseRouting();
        if (limit == GuardedLimit.None) app.UseCors("everyone");
        else app.UseCors();
        app.UseRateLimiter();
        app.UseAntiforgery();
        app.MapGet("/token", (HttpContext context, IAntiforgery antiforgery) => TypedResults.Text(antiforgery.GetAndStoreTokens(context).RequestToken));
        switch (transport, limit)
        {
            case (GuardedTransport.MinimalApi, GuardedLimit.Token): app.MapRocketsEndpoints().AddEndpointFilter(CheckTokenAsync); break;
            case (GuardedTransport.MinimalApi, _): Limit(app.MapRocketsEndpoints(), limit); break;
            case (GuardedTransport.Controller, _): app.MapControllers(); break;
            case (GuardedTransport.Grpc, GuardedLimit.Policies): app.MapLimitedRocketsService(); break;
            case (GuardedTransport.Grpc, GuardedLimit.None): app.MapUnlimitedRocketsService(); break;
            case (GuardedTransport.ProtoFirstGrpc, GuardedLimit.Policies): app.MapProtoLimitedRocketsService(); break;
            case (GuardedTransport.ProtoFirstGrpc, GuardedLimit.None): app.MapProtoUnlimitedRocketsService(); break;
            case (GuardedTransport.GraphQL, GuardedLimit.Token):
                app.UseWhen(context => context.Request.Path.StartsWithSegments("/graphql", StringComparison.Ordinal), graphql => graphql.Use(CheckTokenAsync));
                app.MapGraphQL();
                break;
            case (GuardedTransport.GraphQL, _): Limit(app.MapGraphQL(), limit); break;
            default: throw new ArgumentOutOfRangeException(nameof(limit), limit, "Nothing asks for a token on this transport.");
        }

        await app.StartAsync();
        return app;
    }

    private static void Limit(IEndpointConventionBuilder endpoints, GuardedLimit limit)
    {
        if (limit == GuardedLimit.Policies) endpoints.RequireCors(Partners).RequireRateLimiting(Once);
        else endpoints.WithMetadata(new DisableCorsAttribute()).DisableRateLimiting();
    }

    private static async ValueTask<object?> CheckTokenAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        await context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context.HttpContext) ? await next(context) : TypedResults.BadRequest();

    private static async Task CheckTokenAsync(HttpContext context, RequestDelegate next)
    {
        if (await context.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(context)) await next(context);
        else context.Response.StatusCode = StatusCodes.Status400BadRequest;
    }
}

[EnableCors(LimitedApp.Partners)]
[EnableRateLimiting(LimitedApp.Once)]
[OperationHost(Group = "limited")]
[Operation<CreateRocket.Request>]
public partial class LimitedRocketsController;

[DisableCors]
[DisableRateLimiting]
[OperationHost(Group = "unlimited")]
[Operation<CreateRocket.Request>]
public partial class UnlimitedRocketsController;

[RequireAntiforgeryToken]
[OperationHost(Group = "token")]
[Operation<CreateRocket.Request>]
public partial class TokenRocketsController;

/// <summary>The controllers of an application that are served under a route of their own.</summary>
[Route("admin/[controller]")]
public abstract class AdminController : ControllerBase;

[Operation<CreateRocket.Request>(Route = "new")]
public partial class AdminRocketsController : AdminController;

[EnableCors(LimitedApp.Partners)]
[EnableRateLimiting(LimitedApp.Once)]
[OperationHost(Group = "limited")]
[Operation<CreateRocket.Request>]
public partial class LimitedRocketsService;

[DisableCors]
[DisableRateLimiting]
[OperationHost(Group = "unlimited")]
[Operation<CreateRocket.Request>]
public partial class UnlimitedRocketsService;
