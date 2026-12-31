using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;

namespace Events.AsyncApi.Tests;

/// <summary>An application with event hosts, wired by its joints alone.</summary>
internal static class Application
{
    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    public static async Task<WebApplication> Start(Action<WebApplicationBuilder>? configure = null, Action<WebApplication>? map = null)
    {
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = "Production", ApplicationName = typeof(Application).Assembly.GetName().Name }
        );
        builder.WebHost.UseTestServer();
        configure?.Invoke(builder);
        var app = await builder.ConfigureDovetail(Cancellation);
        ( map ?? MapHosts )(app);
        await app.StartAsync(Cancellation);
        return app;
    }

    public static void MapHosts(IEndpointRouteBuilder app)
    {
        app.MapLaunchEvents();
        app.MapCrewEvents();
        app.MapUnionEvents();
        app.MapPlanEvents();
        app.MapPadUpdates();
        app.MapPadLogEvents();
    }

    /// <summary>Asks for a document.</summary>
    public static async Task<string> Document(this WebApplication app, string name, string kind = "asyncapi") =>
        await app.GetTestClient().GetStringAsync(new Uri($"/{kind}/{name}.json", UriKind.Relative), Cancellation);

    /// <summary>Asks for an AsyncAPI document and reads it.</summary>
    public static async Task<JsonNode> Read(this WebApplication app, string name) => JsonNode.Parse(await app.Document(name))!;
}
