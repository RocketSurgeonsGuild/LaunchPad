using System.Reflection;

using Microsoft.AspNetCore.Builder;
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
                // Anyone may send it, so there is nothing to turn off.
                app.MapPost("/ping", () => "").RequireAccessOf<Ping.Request>().AllowAnonymous();
            }
        );
    }

    private static Task<WebApplication> Start(Action<WebApplication> map, Type? controller = null) =>
        Application.Start(
            map,
            builder =>
            {
                builder.Services.AddControllers()
                       .AddApplicationPart(typeof(GuardedController).Assembly)
                       .ConfigureApplicationPartManager(it => it.FeatureProviders.Add(new WithoutOpenControllers(controller)));
                builder.Services.AddCodeFirstGrpc();
                builder.Services.AddSignalR();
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
