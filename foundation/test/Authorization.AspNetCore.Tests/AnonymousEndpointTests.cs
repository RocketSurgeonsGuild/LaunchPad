using System.Net;
using System.Reflection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;

using ProtoBuf.Grpc.Server;

using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

namespace Authorization.AspNetCore.Tests;

/// <summary>An application doesn't start when something turns the rules of an endpoint off.</summary>
public class AnonymousEndpointTests
{
    public static IEnumerable<Func<(string Name, Action<WebApplication> Map)>> Open()
    {
        yield return () => ("/one", app => app.MapPost("/one", () => "").RequireAccessOf<LaunchRocket.Request>().AllowAnonymous());
        yield return () => ("/group/one", app => app.MapGroup("/group").AllowAnonymous().MapPost("/one", () => "").RequireAccessOf<LaunchRocket.Request>());
        yield return () => ("/group/one", app => app.MapGroup("/group").RequireAccessOf<LaunchRocket.Request>().MapPost("/one", () => "").AllowAnonymous());
        yield return () => ("/nothing", app => app.MapPost("/nothing", () => "").RequireAccessOf<SaysNothing.Request>().AllowAnonymous());
        yield return () => ("/rule", app => app.MapPost("/rule", () => "").WithMetadata(new Rocket.Surgery.LaunchPad.Authorization.RequireScopeAttribute("a")).AllowAnonymous());
        yield return () => ("GuardedController.Launch", app => app.MapControllers().AllowAnonymous());
        yield return () => ("Tests.OpenService/Launch", app => app.MapGrpcService<OpenService>());
        yield return () => ("Tests.OpenService/Launch", app => app.MapGrpcService<OpenServiceClass>());
        yield return () => ("Tests.GuardedService/Abort", app => app.MapGrpcService<GuardedService>().AllowAnonymous());
        yield return () => ("/hub", app => app.MapHub<OpenHub>("/hub").RequireAccessOf<LaunchRocket.Request>());
        yield return () => ("/hub", app => app.MapHub<LaunchHub>("/hub").RequireAccessOf<LaunchRocket.Request>().AllowAnonymous());
        // Routing replaces these with the action, and the rules stay behind.
        yield return () => ("Fallback", app => app.MapFallbackToController("Beside", "Guarded").RequireAccessOf<LaunchRocket.Request>());
        yield return () => ("Fallback", app => app.MapGroup("/group").RequireAccessOf<LaunchRocket.Request>().MapFallbackToController("Beside", "Guarded"));
    }

    [Test]
    [MethodDataSource(nameof(Open))]
    public async Task Should_Not_Start(string name, Action<WebApplication> map)
    {
        var error = await Assert.That(async () => await Start(map)).Throws<InvalidOperationException>();
        await error!.Message.Should().Contain(name);
    }

    [Test]
    [Arguments(typeof(OpenController))]
    [Arguments(typeof(OpenActionController))]
    public async Task Should_Not_Start_With_A_Controller(Type controller)
    {
        var error = await Assert.That(async () => await Start(app => app.MapControllers(), controller)).Throws<InvalidOperationException>();
        await error!.Message.Should().Contain($"{controller.Name}.Launch");
    }

    /// <summary>Without endpoint routing MVC asks an [Authorize] itself, and no other attribute.</summary>
    [Test]
    public async Task Should_Not_Start_Without_Endpoint_Routing()
    {
        var error = await Assert.That(async () => await Start(app => app.UseMvc(), configure: builder => builder.Services.Configure<MvcOptions>(options => options.EnableEndpointRouting = false)))
                                .Throws<InvalidOperationException>();
        await error!.Message.Should().Contain("GuardedController.Launch");
        await error.Message.Should().NotContain("GuardedController.Beside");
    }

    /// <summary>What the message of the test above says to do.</summary>
    [Test]
    public async Task Should_Ask_The_Rules_Of_Mapped_Controllers_Without_Endpoint_Routing()
    {
        await using var app = await Start(it => it.MapControllers(), configure: builder => builder.Services.Configure<MvcOptions>(options => options.EnableEndpointRouting = false));
        await ( await app.Client(null).PostAsync("/guarded-controller/launch", null, Application.Cancellation) ).StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await ( await app.Client(Application.Alice).PostAsync("/guarded-controller/launch", null, Application.Cancellation) ).StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    /// <summary>ASP.NET Core serves an endpoint that is mapped after the start and before the first request.</summary>
    [Test]
    public async Task Should_Fail_A_Call_To_An_Endpoint_That_Is_Mapped_Later()
    {
        await using var app = await Start(it => it.MapGet("/early", () => ""));
        app.MapPost("/late", () => "launched").RequireAccessOf<LaunchRocket.Request>().AllowAnonymous();
        app.MapPost("/guarded", () => "launched").RequireAccessOf<LaunchRocket.Request>();
        await Assert.That(async () => await app.Client(null).PostAsync("/late", null, Application.Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("/late");
        await ( await app.Client(null).PostAsync("/guarded", null, Application.Cancellation) ).StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await ( await app.Client(Application.Alice).PostAsync("/guarded", null, Application.Cancellation) ).StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    /// <summary>Such an endpoint runs before UseAuthorization() is asked.</summary>
    [Test]
    public async Task Should_Not_Let_Anyone_In_At_An_Endpoint_That_Ends_The_Pipeline_Early()
    {
        await using var app = await Start(it => it.MapPost("/short", () => "launched").RequireAccessOf<LaunchRocket.Request>().ShortCircuit());
        await Assert.That(async () => await app.Client(null).PostAsync("/short", null, Application.Cancellation)).Throws<InvalidOperationException>();
    }

    // Both can answer the path, and routing leaves the first out before anything looks at it.
    [Test]
    public async Task Should_Answer_Where_Only_An_Endpoint_That_Does_Not_Match_Is_Open()
    {
        await using var app = await Start(it => it.MapGet("/early", () => ""));
        app.MapPost("/late/{number:int}", () => "launched").RequireAccessOf<LaunchRocket.Request>().AllowAnonymous();
        app.MapPost("/late/{name}", () => "launched").RequireAccessOf<LaunchRocket.Request>();
        await Assert.That(async () => await app.Client(null).PostAsync("/late/1", null, Application.Cancellation)).Throws<InvalidOperationException>().WithMessageContaining("/late/{number:int}");
        await ( await app.Client(null).PostAsync("/late/one", null, Application.Cancellation) ).StatusCode.Should().BeEqualTo(HttpStatusCode.Unauthorized);
        await ( await app.Client(Application.Alice).PostAsync("/late/one", null, Application.Cancellation) ).StatusCode.Should().BeEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task Should_Start_Where_Nothing_Is_Turned_Off()
    {
        await using var app = await Start(
            app =>
            {
                app.MapControllers();
                app.MapGrpcService<GuardedService>();
                app.MapHub<OpenHub>("/hub");
                app.MapPost("/one", () => "").RequireAccessOf<LaunchRocket.Request>();
                app.MapPost("/open", () => "").AllowAnonymous();
                app.MapFallbackToController("Beside", "Guarded");
                // Anyone may send it, so there is nothing to turn off.
                app.MapPost("/ping", () => "").RequireAccessOf<Ping.Request>().AllowAnonymous();
            }
        );
    }

    private static Task<WebApplication> Start(Action<WebApplication> map, Type? controller = null, Action<WebApplicationBuilder>? configure = null) =>
        Application.Start(
            map,
            builder =>
            {
                builder.Services.AddControllers()
                       .AddApplicationPart(typeof(GuardedController).Assembly)
                       .ConfigureApplicationPartManager(it => it.FeatureProviders.Add(new WithoutOpenControllers(controller)));
                builder.Services.AddCodeFirstGrpc();
                builder.Services.AddSignalR();
                configure?.Invoke(builder);
            }
        );
}

/// <summary>Leaves out the controllers an application doesn't start with, but one.</summary>
internal sealed class WithoutOpenControllers(Type? but = null) : IApplicationFeatureProvider<ControllerFeature>
{
    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        foreach (var open in (Type[])[typeof(OpenController), typeof(OpenActionController)])
        {
            if (open != but) feature.Controllers.Remove(open.GetTypeInfo());
        }
    }
}
