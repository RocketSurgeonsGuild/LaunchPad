using Hosting.Tests.Scaffolding;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     What the SDK adds for access rules (sdk/src/LaunchPad/Sdk/Rocket.Surgery.LaunchPad.Detection.Authorization.targets), and that an
///     ASP.NET Core application needs nothing more than the reference to have a caller and refuse at the endpoint.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkAuthorizationTests(string targetFramework)
{
    private const string Rules = "Rocket.Surgery.LaunchPad.Authorization";
    private const string AspNetCore = "Rocket.Surgery.LaunchPad.Authorization.AspNetCore";
    private const string HotChocolate = "Rocket.Surgery.LaunchPad.Authorization.HotChocolate";
    private const string HotChocolateServer = "HotChocolate.AspNetCore";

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
    ///     A GraphQL server that references the access rules gets the callers of its fields too.
    /// </summary>
    [Test]
    [Arguments(HostModel.AspNetCore, Rules, null, true)]
    // What LPAD6011 says to reference.
    [Arguments(HostModel.AspNetCore, AspNetCore, null, true)]
    [Arguments(HostModel.AspNetCore, "Keryx", null, false)]
    [Arguments(HostModel.GenericHost, Rules, null, false)]
    [Arguments(HostModel.AspNetCore, Rules, "LaunchPadEnableAuthorization", false)]
    [Arguments(HostModel.AspNetCore, Rules, "LaunchPadEnableAspNetCore", false)]
    [Arguments(HostModel.AspNetCore, Rules, "LaunchPadEnableHotChocolate", false)]
    public async Task Should_Add_The_Callers_Of_A_GraphQL_Server(HostModel host, string package, string? optOut, bool expected)
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        var project = HostModelShape.Project(host, targetFramework).ItemPackageReference(package).ItemPackageReference(HotChocolateServer);
        if (optOut is { }) project.Property(optOut, "false");
        tree.AddProject("app", host, project);

        var references = ( await tree.Evaluate("app", Cancellation) ).PackageReferences;
        await references.Contains($"{HotChocolate} {{LaunchPadVersion}} (SDK)").Should().BeEqualTo(expected);
    }

    /// <summary>
    ///     The rules come through a library, and the SDK adds nothing for them. The build says that nobody is signed in, and the check refuses
    ///     everybody. With the package for ASP.NET Core it knows who is who.
    /// </summary>
    [Test]
    public async Task Should_Guard_An_Application_That_Has_The_Rules_Through_A_Library()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var keryx = Repository.PackageVersion("Keryx", targetFramework);
        // A root namespace of its own: Dovetail writes a type into it that names the library's joints, and the application's would hide it.
        tree.AddProject(
            "library",
            HostModel.None,
            HostModelShape.Project(HostModel.None, targetFramework).Property("RootNamespace", "Throwaway.Library").Property("ImplicitUsings", "enable").ItemPackageReference(Rules, packed.Version).ItemPackageReference("Keryx", keryx)
        );
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "library", "Program.cs"), Usings + "namespace Throwaway;\n" + Request, Cancellation);
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .Property("ImplicitUsings", "enable")
                         .ItemProjectReference("../library/library.csproj")
                         .ItemPackageReference("Keryx", keryx)
                         .ItemPackageReference(AspNetCore, packed.Version, condition: "'$(Callers)' == 'true'");
        tree.AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), Usings + Server("app.MapGet(\"/launch\", Launch);", "builder.Services.AddAuthorization();") + Handler, Cancellation);

        await ( await DotnetCli.Run("build app --nologo -nodeReuse:false", tree.Directory, cancellationToken: Cancellation) ).Should().Contain("warning LPAD6011: This web application has");
        await ( await tree.Run("app", Cancellation) ).Trim().ReplaceLineEndings("\n").Should().BeEqualTo("alice: 200 Unauthorized\nbob: 200 Unauthorized\nnobody: 200 Unauthorized");

        await ( await DotnetCli.Run("build app --nologo -nodeReuse:false -p:Callers=true", tree.Directory, cancellationToken: Cancellation) ).Should().NotContain("LPAD6011");
        await ( await tree.Run("app", Cancellation) ).Trim().ReplaceLineEndings("\n").Should().BeEqualTo("alice: 200 launched by alice\nbob: 200 Forbidden\nnobody: 200 Unauthorized");
    }

    /// <summary>
    ///     HotChocolate gives each query a service scope of its own, in which nobody is the caller without the package the SDK adds.
    /// </summary>
    [Test]
    public async Task Should_Guard_The_Queries_Of_A_GraphQL_Server_Built_From_The_Packages()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .ItemPackageReference(Rules, packed.Version)
                         .ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework))
                         .ItemPackageReference(HotChocolateServer, Repository.PackageVersion(HotChocolateServer, targetFramework));
        tree.AddProject("app", HostModel.AspNetCore, application);
        const string query = """

            public sealed class Query
            {
                public async Task<string?> Launch(ISender sender, CancellationToken stop)
                {
                    var answer = ( await sender.Send(new LaunchRocket.Request(), stop) ).Value;
                    return answer as string ?? answer?.GetType().Name;
                }
            }

            """;
        await File.WriteAllTextAsync(
            Path.Combine(tree.Directory, "app", "Program.cs"),
            WebUsings + Usings + Server("app.MapGraphQL(\"/launch\");", "builder.Services.AddGraphQLServer().AddQueryType<Query>();", "?query=%7Blaunch%7D") + query + Request + Handler,
            Cancellation
        );

        await tree.Build("app", Cancellation);

        await ( await tree.Run("app", Cancellation) ).Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            alice: 200 {"data":{"launch":"launched by alice"}}
            bob: 200 {"data":{"launch":"Forbidden"}}
            nobody: 200 {"data":{"launch":"Unauthorized"}}
            """
        );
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
        await File.WriteAllTextAsync(
            Path.Combine(tree.Directory, "app", "Program.cs"),
            Usings
          + "using Rocket.Surgery.LaunchPad.Authorization.AspNetCore;\n"
          + Server(
                """
                var launch = app.MapGet("/launch", Launch).RequireAccessOf<LaunchRocket.Request>();
                if (args is ["open"]) launch.AllowAnonymous();
                """
            )
          + Request
          + Handler,
            Cancellation
        );

        await tree.Build("app", Cancellation);

        await ( await tree.Run("app", "guarded", Cancellation) ).Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            """
            alice: 200 launched by alice
            bob: 403 Bearer error="insufficient_scope", scope="rockets:write"
            nobody: 401 Bearer scope="rockets:write"
            """
        );
        await ( await tree.Run("app", "open", Cancellation) ).Trim().Should().BeEqualTo("InvalidOperationException about /launch");
    }

    // Instead of the implicit ones: HotChocolate has a Path too, which code that Dovetail generates then can't tell from the one of System.IO.
    private const string WebUsings = """
        using System;
        using System.Linq;
        using System.Net.Http;
        using System.Threading;
        using System.Threading.Tasks;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Hosting;
        using Microsoft.AspNetCore.Http;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Microsoft.Extensions.Logging;

        """;

    private const string Usings = """
        #nullable enable
        using System.Security.Claims;
        using System.Text.Encodings.Web;
        using Keryx;
        using Microsoft.Extensions.DependencyInjection;
        using Rocket.Surgery.LaunchPad.Authorization;
        using Rocket.Surgery.LaunchPad.Foundation;

        """;

    private const string Request = """

        public static partial class LaunchRocket
        {
            [RequireScope("rockets:write")]
            public sealed record Request : IRequest<Result>;

            public readonly union Result(string, Unauthorized, Forbidden);

            // An application without the package for ASP.NET Core has no provider, so the handler asks for one when it runs.
            private static async ValueTask<Result> Handle(Request request, IServiceProvider services, CancellationToken cancellationToken) =>
                $"launched by {( await services.GetRequiredService<ICallerProvider>().GetCallerAsync(cancellationToken) )?.Identity?.Name}";
        }

        """;

    private const string Handler = """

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

        """;

    // Alice may launch, Bob may not, and somebody is not signed in. What each of them gets is what the application writes.
    private static string Server(string map, string services = "", string query = "") => $$"""
        using Microsoft.AspNetCore.Authentication;
        using Microsoft.AspNetCore.Hosting.Server;
        using Microsoft.AspNetCore.Hosting.Server.Features;
        using Microsoft.Extensions.Options;
        using Throwaway;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddAuthentication("Header").AddScheme<AuthenticationSchemeOptions, HeaderHandler>("Header", null);
        {{services}}
        await using var app = await builder.ConfigureDovetail();
        {{map}}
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
            using var response = await http.GetAsync($"{address}/launch{{query}}");
            Console.WriteLine($"{name}: {(int)response.StatusCode} {( response.IsSuccessStatusCode ? await response.Content.ReadAsStringAsync() : response.Headers.WwwAuthenticate.ToString() )}");
        }

        await app.StopAsync();

        static async Task<string?> Launch(ISender sender, CancellationToken stop)
        {
            var answer = ( await sender.Send(new LaunchRocket.Request(), stop) ).Value;
            return answer as string ?? answer?.GetType().Name;
        }

        """;
}
