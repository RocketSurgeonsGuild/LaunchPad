using System.Text.Json.Nodes;
using Bielu.AspNetCore.AsyncApi.Services;
using ByteBard.AsyncAPI.Models;
using Events.AsyncApi.Tests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Events.Authorization.Tests;

/// <summary>The AsyncAPI documents say what a client needs to connect.</summary>
public class AccessDocumentTests
{
    [Test]
    [Arguments("internal", """[{"type":"http","description":"A bearer token.","scheme":"bearer","x-scopes":["launches:read"]}]""")]
    [Arguments("internal-v2", """[{"type":"http","description":"A bearer token.","scheme":"bearer"}]""")]
    [Arguments("internal-v3", """[{"type":"http","description":"A bearer token.","scheme":"bearer","x-scopes":["launches:read","crew:read"]},{"type":"http","description":"A bearer token.","scheme":"bearer","x-scopes":["launches:read","crew:write"]}]""")]
    public async Task Should_List_What_A_Client_Needs(string name, string expected)
    {
        await using var app = await Application.Start();
        await ( await Security(app, name) ).Should().BeEqualTo(expected);
    }

    // Its scopes are the standard's own there.
    [Test]
    [Arguments("tokens", """"type":"openIdConnect"""")]
    [Arguments("login", """"type":"oauth2"""")]
    public async Task Should_Use_The_Scheme_The_Application_Declares(string scheme, string type)
    {
        await using var app = await Start("internal-v3", "key", "broker", scheme);

        // ByteBard.AsyncAPI writes the scopes of an OAuth 2.0 flow under a name that isn't the standard's, in the application's own scheme too.
        var security = await Security(app, "internal-v3", isStandard: scheme != "login");
        await security.Should().Contain(type);
        await security.Should().Contain(""""scopes":["launches:read","crew:write"]"""");
        await security.Should().NotContain("X-Key");
        await security.Should().NotContain("x-scopes");
    }

    // The endpoint takes no other, whether or not that one has scopes.
    [Test]
    public async Task Should_Use_The_Schemes_The_Host_Names()
    {
        await using var app = await Start("internal-v4", "tokens", Application.Scheme);
        await ( await Security(app, "internal-v4") ).Should().BeEqualTo("""[{"type":"httpApiKey","name":"X-Scopes","in":"header","x-scopes":["launches:read"]}]""");
    }

    [Test]
    public async Task Should_Not_Offer_Another_Scheme_Where_The_One_The_Host_Names_Is_Missing()
    {
        await using var app = await Start("internal-v4", "tokens");
        await ( await Security(app, "internal-v4") ).Should().BeEqualTo("""[{"type":"http","description":"The authentication scheme Header of the application.","scheme":"Header","x-scopes":["launches:read"]}]""");
    }

    // A document has the servers of all its hosts, and a client of an endpoint doesn't sign in to a broker.
    [Test]
    public async Task Should_Leave_Out_The_Scheme_Of_A_Broker()
    {
        await using var app = await Start("internal", "broker");
        await ( await Security(app, "internal") ).Should().BeEqualTo("""[{"type":"http","description":"A bearer token.","scheme":"bearer","x-scopes":["launches:read"]}]""");
    }

    private static readonly Dictionary<string, AsyncApiSecurityScheme> Schemes = new()
    {
        ["key"] = new() { Type = SecuritySchemeType.HttpApiKey, Name = "X-Key", In = ParameterLocation.Header },
        ["broker"] = new() { Type = SecuritySchemeType.UserPassword },
        ["tokens"] = new() { Type = SecuritySchemeType.OpenIdConnect, OpenIdConnectUrl = new("https://login.example/.well-known/openid-configuration") },
        ["login"] = new()
        {
            Type = SecuritySchemeType.OAuth2,
            Flows = new() { ClientCredentials = new() { TokenUrl = new("https://login.example/token"), AvailableScopes = new Dictionary<string, string> { ["launches:read"] = "Reads launches." } } },
        },
        [Application.Scheme] = new() { Type = SecuritySchemeType.HttpApiKey, Name = "X-Scopes", In = ParameterLocation.Header },
    };

    private static Task<WebApplication> Start(string document, params string[] schemes) =>
        Application.Start(
            builder => builder.Services.Configure<AsyncApiOptions>(
                document,
                options => options.AddDocumentTransformer(
                    (it, _, _) =>
                    {
                        it.Components ??= new();
                        foreach (var scheme in schemes) it.Components.SecuritySchemes[scheme] = Schemes[scheme];
                        return Task.CompletedTask;
                    }
                )
            )
        );

    private static async Task<string?> Security(WebApplication app, string name, bool isStandard = true)
    {
        var text = await app.GetTestClient().GetStringAsync(new Uri($"/asyncapi/{name}.json", UriKind.Relative), Application.Cancellation);
        if (isStandard) await AsyncApiSchema.Errors(text).Should().BeEmpty();
        var operation = JsonNode.Parse(text)!["operations"]!.AsObject().Single().Value!;
        return operation["security"]?.ToJsonString(new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    }
}
