using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     What the SDK adds for access rules (src/Sdks/LaunchPad/Sdk/Rocket.Surgery.LaunchPad.Detection.Authorization.targets), and that an
///     ASP.NET Core application needs nothing more than the reference to have a caller and refuse at the endpoint.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkAuthorizationTests(string targetFramework)
{
    private const string Rules = "Rocket.Surgery.LaunchPad.Authorization";
    private const string AspNetCore = "Rocket.Surgery.LaunchPad.Authorization.AspNetCore";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     An ASP.NET Core application that references the access rules gets its callers. Nothing else does, nor one that opted out.
    /// </summary>
    [Test]
    [Arguments(HostModel.AspNetCore, Rules, null, true)]
    [Arguments(HostModel.AspNetCore, null, null, false)]
    [Arguments(HostModel.AspNetCore, "Keryx", null, false)]
    [Arguments(HostModel.GenericHost, Rules, null, false)]
    [Arguments(HostModel.WebAssembly, Rules, null, false)]
    [Arguments(HostModel.None, Rules, null, false)]
    [Arguments(HostModel.AspNetCore, Rules, "LaunchPadEnableAuthorization", false)]
    [Arguments(HostModel.AspNetCore, Rules, "LaunchPadEnableAspNetCore", false)]
    public async Task Should_Add_The_Callers_Of_An_AspNetCore_Application(HostModel host, string? package, string? optOut, bool expected)
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        var project = HostModelShape.Project(host, targetFramework);
        if (optOut is { }) project.Property(optOut, "false");
        if (package is { }) project.ItemPackageReference(package);
        tree.AddProject("app", host, project);

        var references = ( await tree.Evaluate("app", Cancellation) ).PackageReferences;
        await references.Contains($"{AspNetCore} {{LaunchPadVersion}} (SDK)").Should().BeEqualTo(expected);
    }

    /// <summary>
    ///     From the packages alone: the user of a request is its caller, the endpoint refuses with the scope to ask for, and the application
    ///     doesn't start once the endpoint lets anyone in as well.
    /// </summary>
    [Test]
    public async Task Should_Guard_An_Application_Built_From_The_Packages()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .Property("ImplicitUsings", "enable")
                         .ItemPackageReference(Rules, packed.Version)
                         .ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App, Cancellation);

        await tree.Build("app", Cancellation);

        await ( await tree.Run("app", Cancellation, "guarded") ).Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            alice: 200 launched by alice
            bob: 403 Bearer error="insufficient_scope", scope="rockets:write"
            nobody: 401 Bearer scope="rockets:write"
            """
        );
        await ( await tree.Run("app", Cancellation, "open") ).Trim().Should().BeEqualTo("InvalidOperationException about /launch");
    }

    private const string App = """
        #nullable enable
        using System.Security.Claims;
        using System.Text.Encodings.Web;
        using Keryx;
        using Microsoft.AspNetCore.Authentication;
        using Microsoft.AspNetCore.Hosting.Server;
        using Microsoft.AspNetCore.Hosting.Server.Features;
        using Microsoft.Extensions.Options;
        using Rocket.Surgery.LaunchPad.Authorization;
        using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;
        using Rocket.Surgery.LaunchPad.Foundation;
        using Throwaway;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddAuthentication("Header").AddScheme<AuthenticationSchemeOptions, HeaderHandler>("Header", null);
        await using var app = await builder.ConfigureDovetail();
        var launch = app.MapGet("/launch", async (ISender sender, CancellationToken stop) => ( await sender.Send(new LaunchRocket.Request(), stop) ).Value as string).RequireAccessOf<LaunchRocket.Request>();
        if (args is ["open"]) launch.AllowAnonymous();
        try
        {
            await app.StartAsync();
        }
        catch (InvalidOperationException error)
        {
            Console.WriteLine($"InvalidOperationException about {( error.Message.Contains("/launch", StringComparison.Ordinal) ? "/launch" : error.Message )}");
            return;
        }

        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        foreach (var (name, scope) in new[] { ("alice", "rockets:write"), ("bob", "rockets:read"), ("nobody", "") })
        {
            using var http = new HttpClient();
            if (name != "nobody") http.DefaultRequestHeaders.Add("X-User", $"{name} {scope}");
            using var response = await http.GetAsync($"{address}/launch");
            Console.WriteLine($"{name}: {(int)response.StatusCode} {( response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync() : response.Headers.WwwAuthenticate.ToString() )}");
        }

        await app.StopAsync();

        namespace Throwaway
        {
            public static partial class LaunchRocket
            {
                [RequireScope("rockets:write")]
                public sealed record Request : IRequest<Result>;

                public readonly union Result(string, Unauthorized, Forbidden);

                private static async ValueTask<Result> Handle(Request request, ICallerProvider callers, CancellationToken cancellationToken) =>
                    $"launched by {( await callers.GetCallerAsync(cancellationToken) )?.Identity?.Name}";
            }

            public sealed class HeaderHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
                : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
            {
                protected override Task<AuthenticateResult> HandleAuthenticateAsync()
                {
                    if (Request.Headers["X-User"] is not [{ } user]) return Task.FromResult(AuthenticateResult.NoResult());
                    var parts = user.Split(' ');
                    var identity = new ClaimsIdentity([new(ClaimTypes.Name, parts[0]), new("scope", parts[1])], Scheme.Name);
                    return Task.FromResult(AuthenticateResult.Success(new(new(identity), Scheme.Name)));
                }
            }
        }
        """;
}
