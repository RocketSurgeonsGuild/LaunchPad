using System.Net;
using System.Text;

using Grpc.Core;
using Grpc.Net.Client;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;
using ProtoBuf.Grpc.Server;

namespace Authorization.AspNetCore.Tests;

/// <summary>The endpoints LaunchPad generates ask the access rules of their requests.</summary>
public class GeneratedEndpointTests
{
    private const string MinimalApi = "api/crafts";
    private const string Controller = "api/crafts-controller";

    private static Task<WebApplication> Start(Action<IServiceCollection>? services = null, bool signedIn = false) =>
        Application.Start(
            app =>
            {
                var minimal = app.MapCraftsEndpoints();
                var controllers = app.MapControllers();
                var grpc = app.MapCraftsService();
                if (!signedIn) return;
                minimal.RequireAuthorization();
                controllers.RequireAuthorization();
                grpc.RequireAuthorization();
            },
            builder =>
            {
                builder.Services.AddHttpContextAccessor();
                builder.Services.AddControllers().AddApplicationPart(typeof(CraftsController).Assembly).ConfigureApplicationPartManager(it => it.FeatureProviders.Add(new WithoutOpenControllers()));
                builder.Services.AddCodeFirstGrpc();
                services?.Invoke(builder.Services);
            }
        );

    // Whoever may not send the request learns nothing about what is wrong with it.
    [Test]
    [MatrixDataSource]
    public async Task Should_Refuse_Before_The_Request_Is_Read([Matrix(MinimalApi, Controller)] string host)
    {
        // LaunchPad's joint turns off the 400 of [ApiController], which this test is about.
        await using var app = await Start(services => services.PostConfigure<ApiBehaviorOptions>(options => options.SuppressModelStateInvalidFilter = false));
        foreach (var (route, body, tag, allowed) in ((string, string, string?, HttpStatusCode)[])
                 [
                     ("1", """{"name":"Falcon"}""", "\"1\"", HttpStatusCode.OK),
                     ("1", "{", "\"1\"", HttpStatusCode.BadRequest),
                     ("one", """{"name":"Falcon"}""", "\"1\"", HttpStatusCode.BadRequest),
                     ("1", """{"name":""}""", "\"1\"", HttpStatusCode.UnprocessableEntity),
                     ("1", """{"name":"Falcon"}""", null, HttpStatusCode.PreconditionRequired),
                 ])
        {
            await ( await Put(null) ).Should().BeEqualTo(HttpStatusCode.Unauthorized);
            await ( await Put(Application.Bob) ).Should().BeEqualTo(HttpStatusCode.Forbidden);
            await ( await Put(Application.Alice) ).Should().BeEqualTo(allowed);

            async Task<HttpStatusCode> Put(string? user)
            {
                using var request = new HttpRequestMessage(HttpMethod.Put, $"{host}/{route}") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
                if (tag is { }) request.Headers.TryAddWithoutValidation("If-Match", tag);
                using var response = await app.Client(user).SendAsync(request, Application.Cancellation);
                return response.StatusCode;
            }
        }
    }

    [Test]
    [Arguments(MinimalApi)]
    [Arguments(Controller)]
    public async Task Should_Leave_An_Operation_Without_A_Rule_Reachable(string host)
    {
        await using var app = await Start();
        await ( await Get(app, $"{host}/weather", null) ).Should().BeEqualTo((HttpStatusCode.OK, ""));
        await ( await Get(app, $"{host}/named/falcon", null) ).Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await ( await Get(app, host, Application.Bob) ).Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
    }

    [Test]
    public async Task Should_Leave_A_Grpc_Method_Without_A_Rule_Reachable()
    {
        await using var app = await Start();
        using var channel = Channel(app);
        var service = channel.CreateGrpcService<ICraftsServiceContract>();
        await ( await service.Ping(new(), Context(null)) ).By.Should().BeEqualTo("nobody");
        await ( await service.LaunchRocket(new(), Context(Application.Alice)) ).By.Should().BeEqualTo("alice");
        await ( await Status(async () => await service.LaunchRocket(new(), Context(Application.Bob))) ).Should().BeEqualTo(StatusCode.PermissionDenied);
        await ( await Status(async () => await service.LaunchRocket(new(), Context(null))) ).Should().BeEqualTo(StatusCode.Unauthenticated);
    }

    // The body is no gRPC message, which only a caller who may send the request is told.
    [Test]
    [Arguments(null, "16")]
    [Arguments(Application.Bob, "7")]
    [Arguments(Application.Alice, "13")]
    public async Task Should_Refuse_Before_The_Message_Is_Read(string? user, string status)
    {
        await using var app = await Start();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/crafts.Crafts/LaunchRocket") { Version = HttpVersion.Version20, Content = new ByteArrayContent([9, 9]) };
        request.Content.Headers.ContentType = new("application/grpc");
        using var response = await app.Client(user).SendAsync(request, Application.Cancellation);
        await response.Content.ReadAsByteArrayAsync(Application.Cancellation);
        var answered = response.Headers.TryGetValues("grpc-status", out var header) || response.TrailingHeaders.TryGetValues("grpc-status", out header) ? header.Single() : null;
        await answered.Should().BeEqualTo(status);
    }

    // [AllowAnonymousRequest] is about the request; the application's own authorization still guards the endpoint.
    [Test]
    [MatrixDataSource]
    public async Task Should_Not_Open_The_Endpoint_Of_A_Request_Anyone_May_Send([Matrix(true, false)] bool fallback)
    {
        await using var app = await Start(
            services => services.Configure<AuthorizationOptions>(options =>
                {
                    if (fallback) options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
                }
            ),
            signedIn: !fallback
        );
        foreach (var host in (string[])[MinimalApi, Controller])
        {
            await ( await Get(app, $"{host}/weather", null) ).Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
            await ( await Get(app, $"{host}/weather", Application.Bob) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
        }

        using var channel = Channel(app);
        var service = channel.CreateGrpcService<ICraftsServiceContract>();
        await ( await Status(async () => await service.Ping(new(), Context(null))) ).Should().BeEqualTo(StatusCode.Unauthenticated);
        await ( await service.Ping(new(), Context(Application.Bob)) ).By.Should().BeEqualTo("bob");
    }

    [Test]
    [Arguments(MinimalApi)]
    [Arguments(Controller)]
    public async Task Should_Keep_The_Answer_Out_Of_Shared_Caches(string host)
    {
        await using var app = await Start();
        await ( await Get(app, $"{host}/named/falcon", Application.Alice) ).Should().BeEqualTo((HttpStatusCode.OK, "private"));
        // A shared cache may keep a 404 that says nothing about it.
        await ( await Get(app, $"{host}/named/missing", Application.Alice) ).Should().BeEqualTo((HttpStatusCode.NotFound, "private"));
        await ( await Get(app, host, Application.Alice) ).Should().BeEqualTo((HttpStatusCode.OK, "private"));
        await ( await Get(app, $"{host}/tagged", Application.Alice) ).Should().BeEqualTo((HttpStatusCode.OK, "no-cache, private"));
        await ( await Get(app, $"{host}/tagged", Application.Alice, "\"1\"") ).Should().BeEqualTo((HttpStatusCode.NotModified, "no-cache, private"));
        await ( await Get(app, $"{host}/tagged", Application.Bob, "\"1\"") ).Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
        await ( await Get(app, $"{host}/named/{GetCraft.Shared}", Application.Alice) ).Should().BeEqualTo((HttpStatusCode.OK, "public, max-age=60"));
    }

    // A middleware sets it before the endpoint runs.
    [Test]
    [Arguments(MinimalApi)]
    [Arguments(Controller)]
    public async Task Should_Leave_The_Cache_Control_Of_The_Application_Alone(string host)
    {
        await using var app = await Start(services => services.AddTransient<Microsoft.AspNetCore.Hosting.IStartupFilter, StoresNothing>());
        await ( await Get(app, $"{host}/named/falcon", Application.Alice) ).Should().BeEqualTo((HttpStatusCode.OK, "no-store"));
    }

    private sealed class StoresNothing : Microsoft.AspNetCore.Hosting.IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(
                (context, handle) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return handle(context);
                }
            );
            next(app);
        };
    }

    // Cookie sign-in sends a browser to a page, which a client of an API can't use.
    [Test]
    [Arguments(MinimalApi)]
    [Arguments(Controller)]
    public async Task Should_Not_Redirect_To_A_Sign_In_Page(string host)
    {
        await using var app = await Start(
            services =>
            {
                services.AddAuthentication().AddCookie();
                services.Configure<AuthenticationOptions>(options => options.DefaultChallengeScheme = options.DefaultForbidScheme = CookieAuthenticationDefaults.AuthenticationScheme);
            },
            signedIn: true
        );
        foreach (var route in (string[])["named/falcon", "weather"])
        {
            await ( await Get(app, $"{host}/{route}", null) ).Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        }

        await ( await Get(app, $"{host}/named/falcon", Application.Bob) ).Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
    }

    private static async Task<(HttpStatusCode Status, string CacheControl)> Get(WebApplication app, string route, string? user, string? tag = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, route);
        if (tag is { }) request.Headers.TryAddWithoutValidation("If-None-Match", tag);
        using var response = await app.Client(user).SendAsync(request, Application.Cancellation);
        return (response.StatusCode, response.Headers.CacheControl?.ToString() ?? "");
    }

    private static GrpcChannel Channel(WebApplication app) =>
        GrpcChannel.ForAddress(app.GetTestServer().BaseAddress, new() { HttpHandler = app.GetTestServer().CreateHandler() });

    private static CallContext Context(string? user) =>
        new(new CallOptions(user is null ? [] : new Metadata { { "x-user", user } }, cancellationToken: Application.Cancellation));

    private static async Task<StatusCode> Status(Func<Task> call) => ( await call.Should().Throw<RpcException>() )!.StatusCode;
}
