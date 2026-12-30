using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace Authorization.AspNetCore.Tests;

/// <summary>The OpenAPI documents say who may call each generated operation, in the application's own security scheme.</summary>
public class ScopeDocumentTests
{
    private const string MinimalApi = "crafts";
    private const string Controller = "crafts-controller";

    [Test]
    [MatrixDataSource]
    public async Task Should_List_The_Scopes_Of_Each_Operation([Matrix(MinimalApi, Controller)] string host)
    {
        var document = await Document(host);

        await Security(document, host, "{id}", "put").Should().BeEqualTo("""[{"Bearer":["rockets:write"]}]""");
        await Security(document, host, "", "get").Should().BeEqualTo("""[{"Bearer":["rockets:read"]}]""");
        // Both rules have to pass, and one scope is enough for the second.
        await Security(document, host, "stacked", "get").Should().BeEqualTo("""[{"Bearer":["rockets:read","crew:read"]},{"Bearer":["rockets:read","crew:write"]}]""");
        // What a policy asks nobody can read, only that the caller has to be signed in.
        await Security(document, host, "policy", "get").Should().BeEqualTo("""[{"Bearer":[]}]""");
        await Security(document, host, "weather", "get").Should().BeNull();
        await Security(document, host, "news", "get").Should().BeNull();
    }

    // The two rules make 20 sets.
    [Test]
    [MatrixDataSource]
    public async Task Should_List_The_First_Sixteen_Sets([Matrix(MinimalApi, Controller)] string host)
    {
        var requirements = JsonNode.Parse(Security(await Document(host), host, "parts", "get")!)!.AsArray();

        await requirements.Count.Should().BeEqualTo(16);
        await requirements.Select(it => it!.ToJsonString()).Distinct().Count().Should().BeEqualTo(16);
        await requirements[0]!.ToJsonString().Should().BeEqualTo("""{"Bearer":["b1","a1"]}""");
    }

    // The endpoint takes the key and no token.
    [Test]
    [MatrixDataSource]
    public async Task Should_Use_The_Scheme_The_Operation_Names([Matrix(MinimalApi, Controller)] string host)
    {
        var document = await Document(
            host,
            it =>
            {
                Declare(it, "key", new() { Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = "X-Key" });
                Declare(it, "tokens", new() { Type = SecuritySchemeType.OpenIdConnect, OpenIdConnectUrl = new("https://login.example/.well-known/openid-configuration") });
            }
        );

        await Security(document, host, "parts", "get").Should().StartWith("""[{"key":["b1","a1"]},{"key":""");
        await Security(document, host, "parts", "get").Should().NotContain("tokens");
        await Security(document, host, "{id}", "put").Should().BeEqualTo("""[{"tokens":["rockets:write"]}]""");
    }

    [Test]
    public async Task Should_Declare_A_Bearer_Token_Where_The_Application_Declares_No_Scheme()
    {
        var document = await Document(MinimalApi);

        await document["components"]!["securitySchemes"]!.ToJsonString().Should().BeEqualTo("""{"Bearer":{"type":"http","description":"A bearer token.","scheme":"bearer"}}""");
    }

    [Test]
    public async Task Should_Use_The_Scheme_The_Application_Declares()
    {
        var document = await Document(MinimalApi, it => Declare(it, "tokens", new() { Type = SecuritySchemeType.OpenIdConnect, OpenIdConnectUrl = new("https://login.example/.well-known/openid-configuration") }));

        await document["components"]!["securitySchemes"]!.AsObject().Count.Should().BeEqualTo(1);
        await Security(document, MinimalApi, "{id}", "put").Should().BeEqualTo("""[{"tokens":["rockets:write"]}]""");
    }

    // The scopes are those of the tokens, so the key isn't said to be enough.
    [Test]
    public async Task Should_Prefer_The_Scheme_That_Has_Scopes()
    {
        var document = await Document(
            MinimalApi,
            it =>
            {
                Declare(it, "key", new() { Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = "X-Key" });
                Declare(it, "tokens", new() { Type = SecuritySchemeType.OpenIdConnect, OpenIdConnectUrl = new("https://login.example/.well-known/openid-configuration") });
            }
        );

        await Security(document, MinimalApi, "{id}", "put").Should().BeEqualTo("""[{"tokens":["rockets:write"]}]""");
    }

    [Test]
    public async Task Should_List_Every_Scheme_Where_None_Has_Scopes()
    {
        var document = await Document(
            MinimalApi,
            it =>
            {
                Declare(it, "session", new() { Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Cookie, Name = "session" });
                Declare(it, "key", new() { Type = SecuritySchemeType.ApiKey, In = ParameterLocation.Header, Name = "X-Key" });
            }
        );

        await Security(document, MinimalApi, "{id}", "put").Should().BeEqualTo("""[{"key":["rockets:write"]},{"session":["rockets:write"]}]""");
    }

    // OpenAPI 3.0 allows scopes for OAuth 2.0 and OpenID Connect only.
    [Test]
    public async Task Should_Leave_The_Scopes_Of_A_Bearer_Token_Out_Of_An_OpenApi_3_0_Document()
    {
        var document = await Document(MinimalApi, static it => it.OpenApiVersion = OpenApiSpecVersion.OpenApi3_0);

        await Security(document, MinimalApi, "stacked", "get").Should().BeEqualTo("""[{"Bearer":[]}]""");
    }

    [Test]
    public async Task Should_Say_That_Anyone_May_Call_An_Open_Operation_Where_The_Document_Asks_For_A_Sign_In()
    {
        var document = await Document(
            MinimalApi,
            static it => it.AddDocumentTransformer(
                static (document, _, _) =>
                {
                    document.AddComponent<IOpenApiSecurityScheme>("tokens", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer" });
                    document.Security = [new() { [new("tokens", document)] = [] }];
                    return Task.CompletedTask;
                }
            )
        );

        await Security(document, MinimalApi, "news", "get").Should().BeEqualTo("[]");
        // Anyone may send the request, and the application may still ask for a sign-in at the endpoint, with a fallback policy for example.
        await Security(document, MinimalApi, "weather", "get").Should().BeNull();
        await Security(document, MinimalApi, "{id}", "put").Should().BeEqualTo("""[{"tokens":["rockets:write"]}]""");
    }

    [Test]
    public async Task Should_Keep_The_Requirements_The_Application_Writes()
    {
        var document = await Document(
            MinimalApi,
            static it =>
            {
                Declare(it, "tokens", new() { Type = SecuritySchemeType.Http, Scheme = "bearer" });
                it.AddOperationTransformer(
                    static (operation, context, _) =>
                    {
                        operation.Security = [new() { [new("tokens", context.Document)] = ["own"] }];
                        return Task.CompletedTask;
                    }
                );
            }
        );

        await Security(document, MinimalApi, "{id}", "put").Should().BeEqualTo("""[{"tokens":["own"]}]""");
    }

    private static void Declare(OpenApiOptions options, string name, OpenApiSecurityScheme scheme) =>
        options.AddDocumentTransformer(
            (document, _, _) =>
            {
                document.AddComponent<IOpenApiSecurityScheme>(name, scheme);
                return Task.CompletedTask;
            }
        );

    private static string? Security(JsonNode document, string host, string route, string verb)
    {
        var operation = document["paths"]![$"/api/{host}{( route.Length == 0 ? "" : "/" )}{route}"]![verb]!.AsObject();
        return operation["security"]?.ToJsonString();
    }

    private static async Task<JsonNode> Document(string host, Action<OpenApiOptions>? configure = null)
    {
        await using var app = await Application.Start(
            app =>
            {
                app.MapOpenApi();
                if (host == MinimalApi) app.MapCraftsEndpoints();
                else app.MapControllers();
            },
            builder =>
            {
                builder.Services.AddHttpContextAccessor();
                builder.Services.AddControllers().AddApplicationPart(typeof(CraftsController).Assembly).ConfigureApplicationPartManager(it => it.FeatureProviders.Add(new WithoutOpenControllers()));
                if (configure is { }) builder.Services.AddOpenApi("internal", configure);
            }
        );
        using var client = app.Client(null);
        var text = await client.GetStringAsync(new Uri("openapi/internal.json", UriKind.Relative), Application.Cancellation);
        await Rocket.Surgery.LaunchPad.Tests.OpenApiSchema.Errors(text).Should().BeEmpty();
        return JsonNode.Parse(text)!;
    }
}
