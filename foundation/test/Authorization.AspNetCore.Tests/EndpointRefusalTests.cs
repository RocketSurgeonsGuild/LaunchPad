using System.Net;
using System.Text.RegularExpressions;

using Grpc.Core;
using Grpc.Net.Client;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

using ProtoBuf.Grpc;
using ProtoBuf.Grpc.Client;
using ProtoBuf.Grpc.Server;

using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

namespace Authorization.AspNetCore.Tests;

/// <summary>What an endpoint with the rules of a request answers a caller it refuses.</summary>
public partial class EndpointRefusalTests
{
    private static Task<WebApplication> Start(Action<HeaderOptions>? scheme = null, Action<IServiceCollection>? services = null) =>
        Application.Start(
            app =>
            {
                // Theirs is the answer of the mediator, so nothing may ask the rules in front of it.
                WithoutRules(app.MapCasesEndpoints());
                WithoutRules(app.MapControllers());
                app.MapGrpcService<GuardedService>();
                WithoutRules(app.MapCasesService());
                app.MapPost("guarded/launch", () => "launched").RequireAccessOf<LaunchRocket.Request>();
                app.MapPost("guarded/abort", () => "aborted").RequireAccessOf<AbortLaunch.Request>();
                app.MapPost("guarded/log", () => "read").RequireAccessOf<ReadLog.Request>();
                app.MapPost("guarded/quoted", () => "launched").RequireAccessOf<LaunchEverything.Request>();
                app.MapPost("guarded/ping", () => "pong").RequireAccessOf<Ping.Request>();
                app.MapPost("guarded/nothing", () => "nothing").RequireAccessOf<SaysNothing.Request>();
                app.MapPost("guarded/handler", [RequireAccessOf<LaunchRocket.Request>] () => "launched");
                app.MapGroup("group").RequireAccessOf<LaunchRocket.Request>().MapPost("launch", () => "launched");
                app.MapGet("guarded/beside", () => "open");
            },
            builder =>
            {
                builder.Services.AddControllers().AddApplicationPart(typeof(GuardedController).Assembly).ConfigureApplicationPartManager(it => it.FeatureProviders.Add(new WithoutOpenControllers()));
                builder.Services.AddCodeFirstGrpc();
                services?.Invoke(builder.Services);
                if (scheme is { }) builder.Services.Configure(Application.Scheme, scheme);
            }
        );

    private static void WithoutRules(IEndpointConventionBuilder endpoints) =>
        endpoints.Add(
            endpoint =>
            {
                if (endpoint.DisplayName?.Contains("Guarded", StringComparison.Ordinal) is true) return;
                foreach (var rules in endpoint.Metadata.OfType<RequireAccessOfAttribute<LaunchRocket.Request>>().ToList()) endpoint.Metadata.Remove(rules);
            }
        );

    private static async Task<Answer> Post(WebApplication app, string route, string? user)
    {
        using var response = await app.Client(user).PostAsJsonAsync(route, new { }, Application.Cancellation);
        return new(
            response.StatusCode,
            response.Content.Headers.ContentType?.ToString(),
            // Each request has an ID of its own.
            TraceId().Replace(await response.Content.ReadAsStringAsync(Application.Cancellation), "\"traceId\":\"\""),
            string.Join("; ", response.Headers.WwwAuthenticate)
        );
    }

    [GeneratedRegex("\"traceId\":\"[^\"]+\"")]
    private static partial Regex TraceId();

    private sealed record Answer(HttpStatusCode Status, string? ContentType, string Body, string Challenge);

    [Test]
    [Arguments("api/cases/launch", "guarded/launch", null)]
    [Arguments("api/cases/launch", "guarded/launch", Application.Bob)]
    [Arguments("api/cases/launch", "guarded/handler", Application.Bob)]
    [Arguments("api/cases/launch", "group/launch", Application.Bob)]
    [Arguments("api/cases-controller/launch", "guarded-controller/launch", null)]
    [Arguments("api/cases-controller/launch", "guarded-controller/launch", Application.Bob)]
    public async Task Should_Answer_As_The_Case_Of_The_Response(string answered, string guarded, string? user)
    {
        await using var app = await Start();
        var expected = await Post(app, answered, user);
        await expected.Status.Should().BeEqualTo(user is null ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden);
        await expected.Body.Should().Contain(user is null ? "\"case\":\"Unauthorized\"" : "\"case\":\"Forbidden\"");

        var actual = await Post(app, guarded, user);
        await ( actual with { Challenge = "" } ).Should().BeEqualTo(expected with { Challenge = "" });
        await actual.Challenge.Should().BeEqualTo(user is null ? "Bearer scope=\"rockets:write\"" : "Bearer error=\"insufficient_scope\", scope=\"rockets:write\"");
    }

    [Test]
    public async Task Should_Let_In_Who_May_Send_The_Request_And_Leave_What_Is_Beside_It_Alone()
    {
        await using var app = await Start();
        foreach (var route in (string[])["guarded/launch", "guarded/handler", "group/launch", "guarded-controller/launch"])
        {
            await ( await Post(app, route, Application.Alice) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
        }

        await ( await app.Client(null).GetStringAsync("guarded/beside", Application.Cancellation) ).Should().BeEqualTo("open");
        await ( await app.Client(null).GetStringAsync("guarded-controller/beside", Application.Cancellation) ).Should().BeEqualTo("open");
        await ( await Post(app, "guarded/ping", null) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    [Arguments("guarded/abort")]
    [Arguments("guarded-controller/abort")]
    public async Task Should_Ask_A_Named_Policy(string route)
    {
        await using var app = await Start();
        await ( await Post(app, route, Application.Dana) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
        var refused = await Post(app, route, Application.Alice);
        await refused.Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
        // Another scope wouldn't make her the director.
        await refused.Challenge.Should().BeEqualTo("");
        await ( await Post(app, route, null) ).Challenge.Should().BeEqualTo("Bearer scope=\"rockets:write\"");
    }

    [Test]
    public async Task Should_Ask_For_One_Of_Several_Scopes()
    {
        await using var app = await Start();
        await ( await Post(app, "guarded/log", Application.Alice) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await Post(app, "guarded/log", null) ).Challenge.Should().BeEqualTo("Bearer scope=\"rockets:read logs:read\"");
    }

    [Test]
    public async Task Should_Let_Nobody_In_For_A_Request_That_States_No_Rule()
    {
        await using var app = await Start();
        var refused = await Post(app, "guarded/nothing", Application.Alice);
        await refused.Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
        await refused.Challenge.Should().BeEqualTo("");
        await ( await Post(app, "guarded/nothing", null) ).Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
    }

    /// <summary>A cache may keep the answer to a GET, so it is never a gRPC answer with the status 200.</summary>
    [Test]
    public async Task Should_Not_Answer_A_Get_As_Grpc()
    {
        await using var app = await Application.Start(it => it.MapGet("/log", () => "log").RequireAccessOf<LaunchRocket.Request>());
        using var request = new HttpRequestMessage(HttpMethod.Get, "/log") { Content = new ByteArrayContent([]) };
        request.Content.Headers.ContentType = new("application/grpc");
        using var response = await app.Client(null).SendAsync(request, Application.Cancellation);
        await response.StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
    }

    /// <summary>The fallback policy holds beside the rules of a request, and beside a request that anyone may send. The default policy is not asked.</summary>
    [Test]
    public async Task Should_Leave_The_Fallback_Policy_In_Force()
    {
        await using var app = await Start(services: services => services.Configure<AuthorizationOptions>(options =>
                {
                    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireClaim("scope").Build();
                    options.DefaultPolicy = new AuthorizationPolicyBuilder().RequireClaim("director").Build();
                }
            )
        );
        await ( await Post(app, "guarded/ping", null) ).Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await ( await Post(app, "guarded/ping", Application.Bob) ).Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
        await ( await Post(app, "guarded/ping", Application.Alice) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await Post(app, "guarded/launch", Application.Alice) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Should_Refuse_Although_A_Handler_Of_The_Application_Lets_Everybody_Pass()
    {
        await using var app = await Start(services: services => services.AddSingleton<IAuthorizationHandler, LetsEverybodyPass>());
        // It was asked for each rule, which is the application's to decide. A request without one is nobody's.
        await ( await Post(app, "guarded/launch", Application.Bob) ).Status.Should().BeEqualTo(HttpStatusCode.OK);
        await ( await Post(app, "guarded/launch", null) ).Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await ( await Post(app, "guarded/nothing", Application.Alice) ).Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
    }

    private sealed class LetsEverybodyPass : IAuthorizationHandler
    {
        public Task HandleAsync(AuthorizationHandlerContext context)
        {
            foreach (var requirement in context.PendingRequirements) context.Succeed(requirement);
            return Task.CompletedTask;
        }
    }

    [Test]
    [Arguments("Bearer", "Bearer scope=\"rockets:write\"")]
    [Arguments("Bearer realm=\"pad\"", "Bearer realm=\"pad\", scope=\"rockets:write\"")]
    [Arguments("Bearer error=\"invalid_token\"", "Bearer error=\"invalid_token\", scope=\"rockets:write\"")]
    [Arguments("Bearer scope=\"theirs\"", "Bearer scope=\"theirs\"")]
    [Arguments("Basic realm=\"pad\"", "Basic realm=\"pad\"")]
    public async Task Should_Add_The_Scopes_To_The_Challenge_Of_The_Scheme(string challenge, string expected)
    {
        await using var app = await Start(options => options.Challenge = challenge);
        await ( await Post(app, "guarded/launch", null) ).Challenge.Should().BeEqualTo(expected);
    }

    // Quoted text in the header can't hold every character as it is, and part of the scopes would send the client for too few.
    [Test]
    public async Task Should_Name_No_Scopes_In_The_Challenge_Where_One_Does_Not_Fit_In_It()
    {
        await using var app = await Start();
        var nobody = await Post(app, "guarded/quoted", null);
        await nobody.Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await nobody.Challenge.Should().BeEqualTo("Bearer");
        var bob = await Post(app, "guarded/quoted", Application.Bob);
        await bob.Status.Should().BeEqualTo(HttpStatusCode.Forbidden);
        await bob.Challenge.Should().BeEqualTo("Bearer error=\"insufficient_scope\"");
        await ( await Post(app, "guarded/quoted", "erin;scope=rockets:write rockets:\"all\"") ).Status.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Should_Leave_A_Page_Of_A_Scheme_Alone_That_Is_Not_Sent_Yet()
    {
        await using var app = await Start(options => options.Page = "Sign in first.", services => services.AddTransient<IStartupFilter, Buffers>());
        var page = await Post(app, "guarded/launch", null);
        await page.Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await page.Body.Should().BeEqualTo("Sign in first.");
    }

    // As a middleware that compresses or caches answers does.
    private sealed class Buffers : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(
                async (context, handle) =>
                {
                    var body = context.Response.Body;
                    using var buffer = new MemoryStream();
                    context.Response.Body = buffer;
                    await handle(context);
                    context.Response.Body = body;
                    buffer.Position = 0;
                    await buffer.CopyToAsync(body, Application.Cancellation);
                }
            );
            next(app);
        };
    }

    [Test]
    public async Task Should_Leave_The_Answer_Of_A_Scheme_Alone()
    {
        await using (var app = await Start(options => options.RedirectTo = "/login"))
        {
            var redirected = await Post(app, "guarded/launch", null);
            await redirected.Status.Should().BeEqualTo(HttpStatusCode.Redirect);
            await redirected.Body.Should().BeEqualTo("");
        }

        await using (var app = await Start(options => options.Page = "Sign in first."))
        {
            var page = await Post(app, "guarded/launch", null);
            await page.Status.Should().BeEqualTo(HttpStatusCode.Unauthorized);
            await page.Body.Should().BeEqualTo("Sign in first.");
        }
    }

    [Test]
    public async Task Should_Leave_An_Endpoint_Without_The_Rules_Of_A_Request_Alone()
    {
        await using var app = await Application.Start(app => app.MapPost("other", () => "other").RequireAuthorization("Director"));
        await ( await Post(app, "other", Application.Bob) ).Should().BeEqualTo(new Answer(HttpStatusCode.Forbidden, null, "", ""));
    }

    [Test]
    [Arguments(null, false)]
    [Arguments(null, true)]
    [Arguments(Application.Bob, false)]
    [Arguments(Application.Bob, true)]
    public async Task Should_Answer_As_The_Case_Of_The_Response_Over_Grpc(string? user, bool redirects)
    {
        await using var app = await Start(options => options.RedirectTo = redirects ? "/login" : null);
        using var channel = Channel(app);
        var context = Context(user);
        var expected = await Refusal(async () => await channel.CreateGrpcService<ICasesServiceContract>().LaunchRocket(new(), context));
        await (expected.Status, expected.Case).Should().BeEqualTo(user is null ? (StatusCode.Unauthenticated, "Unauthorized") : (StatusCode.PermissionDenied, "Forbidden"));

        var actual = await Refusal(async () => await channel.CreateGrpcService<IGuardedService>().Launch(new(), context));
        await ( actual with { Challenge = null } ).Should().BeEqualTo(expected with { Challenge = null });
        await actual.Challenge.Should().BeEqualTo(user is null ? "Bearer scope=\"rockets:write\"" : "Bearer error=\"insufficient_scope\", scope=\"rockets:write\"");
    }

    [Test]
    public async Task Should_Guard_One_Grpc_Method_And_Ask_A_Named_Policy()
    {
        await using var app = await Start();
        using var channel = Channel(app);
        var guarded = channel.CreateGrpcService<IGuardedService>();
        await ( await guarded.Launch(new(), Context(Application.Alice)) ).By.Should().BeEqualTo("alice");
        await ( await guarded.Beside(new(), Context(null)) ).By.Should().BeEqualTo("open");
        await ( await guarded.Abort(new(), Context(Application.Dana)) ).By.Should().BeEqualTo("dana");
        await ( await Refusal(async () => await guarded.Abort(new(), Context(Application.Alice))) ).Should().BeEqualTo(new GrpcRefusal(StatusCode.PermissionDenied, "You may not send this request.", "Forbidden", null));
    }

    private static GrpcChannel Channel(WebApplication app) =>
        GrpcChannel.ForAddress(app.GetTestServer().BaseAddress, new() { HttpHandler = app.GetTestServer().CreateHandler() });

    private static CallContext Context(string? user) =>
        new(new CallOptions(user is null ? [] : new Metadata { { "x-user", user } }, cancellationToken: Application.Cancellation));

    private static async Task<GrpcRefusal> Refusal(Func<Task> call)
    {
        var error = await call.Should().Throw<RpcException>();
        return new(error!.StatusCode, error.Status.Detail, error.Trailers.GetValue("case"), error.Trailers.GetValue("www-authenticate"));
    }

    private sealed record GrpcRefusal(StatusCode Status, string Detail, string? Case, string? Challenge);
}
