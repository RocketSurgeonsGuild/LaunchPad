using System.Net;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;

using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;

namespace Authorization.AspNetCore.Tests;

/// <summary>
///     The OpenAPI document of hand-written endpoints with the rules of a request says a 403 has <c>WWW-Authenticate</c> where the server sends
///     it: where a rule names a scope.
/// </summary>
public class EndpointDocumentTests
{
    [Test]
    [Arguments("documented/launch", true)]
    [Arguments("documented/log", true)]
    [Arguments("documented/who", false)]
    [Arguments("documented/crew", false)]
    [Arguments("documented/action/launch", true)]
    [Arguments("documented/action/who", false)]
    [Arguments("documented/action/crew", false)]
    public async Task Should_Describe_The_Challenge_Of_A_403_Only_Where_A_Rule_Names_A_Scope(string route, bool challenge)
    {
        await using var app = await Start();
        using var client = app.Client(null);
        var document = await client.GetStringAsync(new Uri("openapi/v1.json", UriKind.Relative), Application.Cancellation);

        var responses = JsonNode.Parse(document)!["paths"]![$"/{route}"]!["post"]!["responses"]!;

        await ( responses["401"]!["headers"]?["WWW-Authenticate"] is { } ).Should().BeTrue();
        await ( responses["403"]!["headers"]?["WWW-Authenticate"] is { } ).Should().BeEqualTo(challenge);
        await OpenApiSchema.Errors(document).Should().BeEmpty();
        // The server does as the document says. Bob is signed in and has neither a scope nor the claim of the crew.
        using var bob = app.Client(Application.Bob);
        using var response = await bob.PostAsync(new Uri(route, UriKind.Relative), null, Application.Cancellation);
        if (response.StatusCode is not HttpStatusCode.OK)
        {
            await response.StatusCode.Should().BeEqualTo(HttpStatusCode.Forbidden);
            await ( response.Headers.WwwAuthenticate.Count > 0 ).Should().BeEqualTo(challenge);
        }
    }

    // The rule is on the endpoints of the actions and not on their descriptors.
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Describe_The_Challenge_Of_Controllers_Mapped_With_A_Rule(bool scope)
    {
        await using var app = await Start(controllers => _ = scope ? controllers.RequireAccessOf<LaunchRocket.Request>() : controllers.RequireAccessOf<WhoAmI.Request>());
        using var client = app.Client(null);
        var document = await client.GetStringAsync(new Uri("openapi/v1.json", UriKind.Relative), Application.Cancellation);

        var refused = JsonNode.Parse(document)!["paths"]!["/documented/action/open"]!["post"]!["responses"]!["403"]!;

        await ( refused["headers"]?["WWW-Authenticate"] is { } ).Should().BeEqualTo(scope);
        using var bob = app.Client(Application.Bob);
        using var response = await bob.PostAsync(new Uri("documented/action/open", UriKind.Relative), null, Application.Cancellation);
        await response.StatusCode.Should().BeEqualTo(scope ? HttpStatusCode.Forbidden : HttpStatusCode.OK);
        await ( response.Headers.WwwAuthenticate.Count > 0 ).Should().BeEqualTo(scope);
    }

    private static Task<WebApplication> Start(Action<ControllerActionEndpointConventionBuilder>? rule = null) =>
        Application.Start(
            app =>
            {
                app.MapOpenApi();
                var controllers = app.MapControllers();
                rule?.Invoke(controllers);
                Documented(app.MapPost("documented/launch", () => "launched")).RequireAccessOf<LaunchRocket.Request>();
                Documented(app.MapPost("documented/log", () => "read")).RequireAccessOf<ReadLog.Request>();
                Documented(app.MapPost("documented/who", () => "you")).RequireAccessOf<WhoAmI.Request>();
                Documented(app.MapPost("documented/crew", () => "crew")).RequireAuthorization("Director");
            },
            builder => builder
                      .Services.AddControllers()
                      .ConfigureApplicationPartManager(it => it.FeatureProviders.Add(new OnlyDocumented()))
        );

    private static RouteHandlerBuilder Documented(RouteHandlerBuilder endpoint) => endpoint.Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden);

    private sealed class OnlyDocumented : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
        {
            foreach (var other in feature.Controllers.Where(it => it.AsType() != typeof(DocumentedController)).ToArray()) feature.Controllers.Remove(other);
        }
    }
}

[ApiController, Route("documented/action/[action]"), ProducesResponseType(StatusCodes.Status401Unauthorized), ProducesResponseType(StatusCodes.Status403Forbidden)]
public class DocumentedController : ControllerBase
{
    [HttpPost, ActionName("launch"), RequireAccessOf<LaunchRocket.Request>] public string Launch() => "launched";
    [HttpPost, ActionName("who"), RequireAccessOf<WhoAmI.Request>] public string Who() => "you";
    [HttpPost, ActionName("open")] public string Open() => "open";
    [HttpPost, ActionName("crew"), Authorize("Director")] public string Crew() => "crew";
}
