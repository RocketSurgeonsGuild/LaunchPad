using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

using CommunityToolkit.Aspire.Hosting.Zitadel;

/// <summary>
///     Zitadel, the identity provider of the showcase, with what the applications need in it: a project with a role for each job, the
///     dashboard as an OpenID Connect application, a service account for the command line tool, and a few users to sign in as.
/// </summary>
/// <remarks>
///     Zitadel starts empty, and gives out IDs of its own, so the AppHost sets it up through its management API once it is ready and hands
///     the IDs to the applications as they start. A real installation does this once, with Terraform or by hand.
/// </remarks>
internal sealed class ShowcaseIdentity(IResourceBuilder<ZitadelResource> zitadel, string tokenFolder)
{
    /// <summary>The password of every user of the showcase. Zitadel wants a capital, a digit and a symbol.</summary>
    public const string Password = "Showcase1!";

    /// <summary>
    ///     The roles of the project, and the users that have them. Each service says what a role may do there (its <c>RoleScopes</c>): Zitadel
    ///     puts a user's roles in the token, and knows nothing of the scopes the requests ask for.
    /// </summary>
    public static readonly (string UserName, string FirstName, string LastName, string[] Roles)[] Users =
    [
        ( "director", "Dana", "Director", ["factory-manager", "launch-director", "flight-controller"] ),
        ( "planner", "Pat", "Planner", ["launch-director", "observer"] ),
        ( "observer", "Olly", "Observer", ["observer"] ),
    ];

    private static readonly (string Key, string Name)[] Roles =
    [
        ( "factory-manager", "Orders boosters and payloads" ),
        ( "launch-director", "Plans, changes and cancels launches" ),
        ( "flight-controller", "Launches early, holds and aborts" ),
        ( "observer", "Sees everything and changes nothing" ),
    ];

    private readonly TaskCompletionSource<Provisioned> _provisioned = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private EndpointReference? _dashboard;

    public IResourceBuilder<ZitadelResource> Zitadel { get; } = zitadel;

    /// <summary>Where Zitadel is: the issuer of the tokens.</summary>
    public EndpointReference Endpoint => Zitadel.GetEndpoint("http");

    /// <summary>What was made in Zitadel. An application that waits for Zitadel starts after it is there.</summary>
    public Task<Provisioned> Ready => _provisioned.Task;

    public void WithDashboard(EndpointReference dashboard) => _dashboard = dashboard;

    public async Task ProvisionAsync(CancellationToken cancellationToken)
    {
        try
        {
            _provisioned.TrySetResult(await ProvisionCoreAsync(cancellationToken));
        }
        catch (Exception exception)
        {
            _provisioned.TrySetException(exception);
            throw;
        }
    }

    private async Task<Provisioned> ProvisionCoreAsync(CancellationToken cancellationToken)
    {
        var address = await Endpoint.GetValueAsync(cancellationToken) ?? throw new InvalidOperationException("Zitadel has no endpoint.");
        using var client = new HttpClient { BaseAddress = new(address) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await ReadTokenAsync(cancellationToken));

        // Roles are in the tokens of this project's applications only when it says so.
        var project = await Post("management/v1/projects", new JsonObject { ["name"] = "Showcase", ["projectRoleAssertion"] = true });
        var projectId = project["id"]!.GetValue<string>();
        await Post(
            $"management/v1/projects/{projectId}/roles/_bulk",
            new JsonObject { ["roles"] = new JsonArray([.. Roles.Select(role => new JsonObject { ["key"] = role.Key, ["displayName"] = role.Name })]) }
        );

        // The dashboard: a web application with a secret, which signs its users in with the authorization code flow. Its access tokens are
        // JWTs with the user's roles, so the three services can read them without asking Zitadel about each one.
        var dashboard = _dashboard is null ? null : await _dashboard.GetValueAsync(cancellationToken);
        var application = await Post(
            $"management/v1/projects/{projectId}/apps/oidc",
            new JsonObject
            {
                ["name"] = "Dashboard",
                ["redirectUris"] = new JsonArray($"{dashboard}/signin-oidc"),
                ["postLogoutRedirectUris"] = new JsonArray($"{dashboard}/signout-callback-oidc"),
                ["responseTypes"] = new JsonArray("OIDC_RESPONSE_TYPE_CODE"),
                ["grantTypes"] = new JsonArray("OIDC_GRANT_TYPE_AUTHORIZATION_CODE", "OIDC_GRANT_TYPE_REFRESH_TOKEN"),
                ["appType"] = "OIDC_APP_TYPE_WEB",
                // ASP.NET Core sends the secret in the form of the token request.
                ["authMethodType"] = "OIDC_AUTH_METHOD_TYPE_POST",
                // Lets the redirect be http://localhost when the AppHost runs without HTTPS.
                ["devMode"] = true,
                ["accessTokenType"] = "OIDC_TOKEN_TYPE_JWT",
                ["accessTokenRoleAssertion"] = true,
                ["idTokenRoleAssertion"] = true,
                ["idTokenUserinfoAssertion"] = true,
            }
        );

        foreach (var user in Users)
        {
            var created = await Post(
                "management/v1/users/human/_import",
                new JsonObject
                {
                    ["userName"] = user.UserName,
                    ["profile"] = new JsonObject { ["firstName"] = user.FirstName, ["lastName"] = user.LastName },
                    ["email"] = new JsonObject { ["email"] = $"{user.UserName}@showcase.localhost", ["isEmailVerified"] = true },
                    ["password"] = Password,
                    ["passwordChangeRequired"] = false,
                }
            );
            await Grant(created["userId"]!.GetValue<string>(), user.Roles);
        }

        // The command line tool has no user: it is a service account, and signs in with its own ID and secret (client credentials).
        var tool = await Post(
            "management/v1/users/machine",
            new JsonObject { ["userName"] = "mission-tool", ["name"] = "Mission tool", ["accessTokenType"] = "ACCESS_TOKEN_TYPE_JWT" }
        );
        var toolId = tool["userId"]!.GetValue<string>();
        await Grant(toolId, ["observer", "factory-manager", "launch-director"]);
        var secret = await Send(HttpMethod.Put, $"management/v1/users/{toolId}/secret", new JsonObject());

        return new(
            projectId,
            application["clientId"]!.GetValue<string>(),
            application["clientSecret"]!.GetValue<string>(),
            secret["clientId"]!.GetValue<string>(),
            secret["clientSecret"]!.GetValue<string>()
        );

        Task<JsonNode> Grant(string userId, string[] roles) => Post(
            $"management/v1/users/{userId}/grants",
            new JsonObject { ["projectId"] = projectId, ["roleKeys"] = new JsonArray([.. roles.Select(role => (JsonNode)role)]) }
        );

        Task<JsonNode> Post(string path, JsonObject body) => Send(HttpMethod.Post, path, body);

        async Task<JsonNode> Send(HttpMethod method, string path, JsonObject body)
        {
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(body) };
            using var response = await client.SendAsync(request, cancellationToken);
            var text = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Zitadel answered {(int)response.StatusCode} to {method} {path}: {text}");
            return JsonNode.Parse(text) ?? new JsonObject();
        }
    }

    // Zitadel writes the token of its first service account into the folder the AppHost mounts, when it sets itself up.
    private async Task<string> ReadTokenAsync(CancellationToken cancellationToken)
    {
        var file = Path.Combine(tokenFolder, ShowcaseIdentityExtensions.TokenFile);
        for (var attempt = 0; attempt < 60; attempt++)
        {
            if (File.Exists(file) && ( await File.ReadAllTextAsync(file, cancellationToken) ).Trim() is { Length: > 0 } token) return token;
            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        throw new InvalidOperationException($"Zitadel wrote no token to {file}. It writes one only when it starts on an empty database.");
    }

    /// <summary>What the AppHost made in Zitadel.</summary>
    /// <param name="ProjectId">The project: the audience of the tokens the services accept.</param>
    /// <param name="DashboardClientId">The dashboard's client ID.</param>
    /// <param name="DashboardClientSecret">The dashboard's client secret.</param>
    /// <param name="ToolClientId">The command line tool's client ID.</param>
    /// <param name="ToolClientSecret">The command line tool's client secret.</param>
    public sealed record Provisioned(string ProjectId, string DashboardClientId, string DashboardClientSecret, string ToolClientId, string ToolClientSecret);
}

internal static class ShowcaseIdentityExtensions
{
    public const string TokenFile = "provisioner.pat";
    private const string TokenMount = "/showcase-token";

    public static ShowcaseIdentity AddShowcaseIdentity(this IDistributedApplicationBuilder builder, IResourceBuilder<PostgresServerResource> postgres)
    {
        // Zitadel runs as a user of its own, which has to be able to write here.
        var tokenFolder = Path.Combine(builder.AppHostDirectory, "obj", "zitadel");
        Directory.CreateDirectory(tokenFolder);
        File.Delete(Path.Combine(tokenFolder, TokenFile));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(
                tokenFolder,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
              | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute
              | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute
            );
        }

        var admin = builder.AddParameter("zitadel-admin", "admin");
        var adminPassword = builder.AddParameter("zitadel-admin-password", ShowcaseIdentity.Password, secret: true);
        var zitadel = builder.AddZitadel("zitadel", username: admin, password: adminPassword)
                             .WithDatabase(postgres)
                              // A service account that may do everything, and its token in a file: what the AppHost sets Zitadel up with.
                             .WithBindMount(tokenFolder, TokenMount)
                             .WithEnvironment("ZITADEL_FIRSTINSTANCE_PATPATH", $"{TokenMount}/{TokenFile}")
                             .WithEnvironment("ZITADEL_FIRSTINSTANCE_ORG_MACHINE_MACHINE_USERNAME", "showcase-provisioner")
                             .WithEnvironment("ZITADEL_FIRSTINSTANCE_ORG_MACHINE_MACHINE_NAME", "Showcase provisioner")
                             .WithEnvironment("ZITADEL_FIRSTINSTANCE_ORG_MACHINE_PAT_EXPIRATIONDATE", "2099-01-01T00:00:00Z")
                              // Zitadel expects TLS unless it is told otherwise, and the integration says so only where Aspire gives the container the
                              // developer certificate. A machine that doesn't trust one, a build server, gets none: plain HTTP there.
                             .WithEnvironment(
                                  static context =>
                                  {
                                      if (context.EnvironmentVariables.ContainsKey("ZITADEL_TLS_CERTPATH")) return;
                                      context.EnvironmentVariables["ZITADEL_TLS_ENABLED"] = "false";
                                      context.EnvironmentVariables["ZITADEL_EXTERNALSECURE"] = "false";
                                  }
                              );

        var identity = new ShowcaseIdentity(zitadel, tokenFolder);
        // Whatever waits for Zitadel waits until this is done too.
        zitadel.OnResourceReady((_, _, cancellationToken) => identity.ProvisionAsync(cancellationToken));
        return identity;
    }

    /// <summary>Tells a service whose tokens to accept: those Zitadel signs for the showcase's project (Authentication:Schemes:Bearer).</summary>
    public static IResourceBuilder<T> WithIdentity<T>(this IResourceBuilder<T> service, ShowcaseIdentity identity)
        where T : IResourceWithEnvironment, IResourceWithWaitSupport =>
        service.WaitFor(identity.Zitadel)
               .WithEnvironment(
                    async context =>
                    {
                        var provisioned = await identity.Ready;
                        context.EnvironmentVariables["Authentication__Schemes__Bearer__Authority"] = identity.Endpoint;
                        context.EnvironmentVariables["Authentication__Schemes__Bearer__ValidAudiences__0"] = provisioned.ProjectId;
                        // Zitadel has HTTPS when the developer certificate is trusted, and plain HTTP on a build server.
                        context.EnvironmentVariables["Authentication__Schemes__Bearer__RequireHttpsMetadata"] = identity.Endpoint.Scheme == "https" ? "true" : "false";
                    }
                );

    /// <summary>Gives the dashboard what it signs its users in with.</summary>
    public static IResourceBuilder<T> WithSignIn<T>(this IResourceBuilder<T> dashboard, ShowcaseIdentity identity)
        where T : IResourceWithEnvironment, IResourceWithWaitSupport =>
        dashboard.WaitFor(identity.Zitadel)
                 .WithEnvironment(
                      async context =>
                      {
                          var provisioned = await identity.Ready;
                          context.EnvironmentVariables["Identity__Authority"] = identity.Endpoint;
                          context.EnvironmentVariables["Identity__ProjectId"] = provisioned.ProjectId;
                          context.EnvironmentVariables["Identity__ClientId"] = provisioned.DashboardClientId;
                          context.EnvironmentVariables["Identity__ClientSecret"] = provisioned.DashboardClientSecret;
                      }
                  );

    /// <summary>Gives the command line tool its service account.</summary>
    public static IResourceBuilder<T> WithServiceAccount<T>(this IResourceBuilder<T> tool, ShowcaseIdentity identity)
        where T : IResourceWithEnvironment, IResourceWithWaitSupport =>
        tool.WaitFor(identity.Zitadel)
            .WithEnvironment(
                 async context =>
                 {
                     var provisioned = await identity.Ready;
                     context.EnvironmentVariables["Identity__Authority"] = identity.Endpoint;
                     context.EnvironmentVariables["Identity__ProjectId"] = provisioned.ProjectId;
                     context.EnvironmentVariables["Identity__ClientId"] = provisioned.ToolClientId;
                     context.EnvironmentVariables["Identity__ClientSecret"] = provisioned.ToolClientSecret;
                 }
             );
}
