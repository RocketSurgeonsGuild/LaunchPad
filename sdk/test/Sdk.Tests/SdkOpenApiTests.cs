using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     <c>Rocket.Surgery.LaunchPad.OpenApi</c>, which the SDK adds to an ASP.NET Core application and to a library that declares hosts, as the
///     generators describe an operation only where the project of its host references OpenAPI. <c>LaunchPadEnableOpenApi</c> set to
///     <c>false</c> leaves it out, and the Scalar viewer with it.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkOpenApiTests(string targetFramework)
{
    private const string AspNetCore = "Rocket.Surgery.LaunchPad.AspNetCore";
    private const string Mvc = "Rocket.Surgery.LaunchPad.AspNetCore.Mvc";
    private const string OpenApi = "Rocket.Surgery.LaunchPad.OpenApi {LaunchPadVersion} (SDK)";
    private const string Scalar = "Rocket.Surgery.LaunchPad.Scalar {LaunchPadVersion} (SDK)";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     Every ASP.NET Core application gets the package. Another project gets it when it references one of the two ASP.NET Core packages itself.
    /// </summary>
    [Test]
    [Arguments(HostModel.AspNetCore, null, true)]
    [Arguments(HostModel.None, AspNetCore, true)]
    [Arguments(HostModel.None, Mvc, true)]
    [Arguments(HostModel.None, null, false)]
    [Arguments(HostModel.None, "Rocket.Surgery.LaunchPad.Foundation", false)]
    [Arguments(HostModel.GenericHost, null, false)]
    [Arguments(HostModel.GenericHost, AspNetCore, true)]
    [Arguments(HostModel.WebAssembly, null, false)]
    public async Task Should_Add_OpenApi_Where_Hosts_Are_Declared(HostModel host, string? package, bool expected)
    {
        var references = await References(host, package, null);

        await references.Contains(OpenApi).Should().BeEqualTo(expected);
        await references.Contains(Scalar).Should().BeEqualTo(host == HostModel.AspNetCore);
    }

    /// <summary>
    ///     The switch leaves both packages out and the rest in. The one of Scalar leaves OpenAPI in.
    /// </summary>
    [Test]
    [Arguments(HostModel.AspNetCore, null, "LaunchPadEnableOpenApi", false)]
    [Arguments(HostModel.AspNetCore, null, "LaunchPadEnableAspNetCore", false)]
    [Arguments(HostModel.AspNetCore, null, "LaunchPadEnableScalar", true)]
    [Arguments(HostModel.None, Mvc, "LaunchPadEnableOpenApi", false)]
    [Arguments(HostModel.None, Mvc, "IsTestProject", false, "true")]
    public async Task Should_Leave_OpenApi_Out(HostModel host, string? package, string property, bool expected, string value = "false")
    {
        var references = await References(host, package, property, value);

        await references.Contains(OpenApi).Should().BeEqualTo(expected);
        await references.Contains(Scalar).Should().BeFalse();
        if (property == "LaunchPadEnableOpenApi" && host == HostModel.AspNetCore) await references.Should().Contain($"{AspNetCore} {{LaunchPadVersion}} (SDK)");
    }

    /// <summary>
    ///     From the packages alone: a library declares a host of endpoints and one of controllers, and the application's document of each
    ///     audience and version has the library's operations. Without OpenAPI both hosts answer, and there is no document.
    /// </summary>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Describe_The_Operations_Of_A_Library(bool enabled)
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var keryx = Repository.PackageVersion("Keryx", targetFramework);
        var library = HostModelShape
                     .Project(HostModel.None, targetFramework)
                     // Dovetail names the class that exports an assembly's joints after its root namespace, which the application has too.
                     .Property("RootNamespace", "Throwaway.Library")
                     .Property("ImplicitUsings", "enable")
                     .ItemInclude("FrameworkReference", "Microsoft.AspNetCore.App")
                     .ItemPackageReference(Mvc, packed.Version)
                     .ItemPackageReference("Keryx", keryx);
        var application = HostModelShape
                         .Project(HostModel.AspNetCore, targetFramework)
                         .Property("ImplicitUsings", "enable")
                         .ItemProjectReference("../library/library.csproj")
                         .ItemPackageReference("Keryx", keryx);
        if (!enabled)
        {
            library.Property("LaunchPadEnableOpenApi", "false");
            application.Property("LaunchPadEnableOpenApi", "false");
        }

        tree.AddProject("library", HostModel.None, library).AddProject("app", HostModel.AspNetCore, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "library", "Program.cs"), Library, Cancellation);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App, Cancellation);

        await tree.Build("app", Cancellation);

        const string Answers = """
            /api/v2/rockets/Falcon: Falcon rocket
            /api/pads/39A: 39A pad

            """;
        await ( await tree.Run("app", Cancellation) ).Trim().ReplaceLineEndings("\n").Should().BeEqualTo(
            Answers
          + ( enabled
                ? """
                  internal: get /api/pads/{name}
                  public-v2: get /api/v2/rockets/{name}
                  v1: nothing
                  """
                : """
                  internal: NotFound
                  public-v2: NotFound
                  v1: NotFound
                  """ )
        );
    }

    /// <summary>
    ///     The SDK adds nothing to a library that gets the ASP.NET Core package through another one, and there is no SDK in some. LPAD1061 then says
    ///     on each host that no document describes its operations, until the library references OpenAPI or says that it leaves it out.
    /// </summary>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Warn_About_A_Library_Whose_Operations_No_Document_Describes(bool withSdk)
    {
        const string Warning = "warning LPAD1061: No OpenAPI document will describe the operations of ";
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var keryx = Repository.PackageVersion("Keryx", targetFramework);
        // MSBuild takes the nearest Directory.Build.props only, so this one keeps the SDK of the tree out of the library.
        if (!withSdk) tree.AddFile("library/Directory.Build.props", ProjectCreator.Create().Property("NuGetAudit", "false"));
        tree.AddProject("library", HostModel.None, Project()).AddProject(
            "app",
            HostModel.AspNetCore,
            HostModelShape
               .Project(HostModel.AspNetCore, targetFramework)
               .Property("ImplicitUsings", "enable")
               .ItemProjectReference("../library/library.csproj")
               .ItemPackageReference("Keryx", keryx)
        );
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "library", "Program.cs"), Library, Cancellation);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App, Cancellation);

        var output = await tree.Build("app", Cancellation);
        await output.Should().Contain(Warning + "RocketsEndpoints, as library doesn't reference OpenAPI; add a PackageReference to Rocket.Surgery.LaunchPad.OpenApi");
        await output.Should().Contain(Warning + "PadsController");
        await ( await tree.Run("app", Cancellation) ).Should().Contain("/api/v2/rockets/Falcon: Falcon rocket").And.Contain("public-v2: NotFound");

        tree.AddFile("library/library.csproj", Project().Property("LaunchPadEnableOpenApi", "false"));
        await ( await tree.Build("app", Cancellation) ).Should().NotContain("LPAD1061");

        tree.AddFile("library/library.csproj", Project().ItemPackageReference("Rocket.Surgery.LaunchPad.OpenApi", packed.Version));
        await ( await tree.Build("app", Cancellation) ).Should().NotContain("LPAD1061");
        await ( await tree.Run("app", Cancellation) ).Should().Contain("public-v2: get /api/v2/rockets/{name}").And.Contain("internal: get /api/pads/{name}");

        // Of its own, as the library and the application would each have the class with their joints in the one namespace.
        ProjectCreator Project() => HostModelShape
                                   .Project(HostModel.None, targetFramework)
                                   .Property("RootNamespace", "Throwaway.Library")
                                   .Property("ImplicitUsings", "enable")
                                   .ItemInclude("FrameworkReference", "Microsoft.AspNetCore.App")
                                   // With the SDK a package that brings the ASP.NET Core one, as a direct reference to that one gets OpenAPI from the SDK.
                                   .ItemPackageReference(withSdk ? "Rocket.Surgery.LaunchPad.Grpc" : Mvc, packed.Version)
                                   .ItemPackageReference("Keryx", keryx);
    }

    private async Task<IReadOnlyList<string>> References(HostModel host, string? package, string? property, string value = "false")
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        var project = HostModelShape.Project(host, targetFramework);
        if (package is { }) project.ItemPackageReference(package);
        if (property is { }) project.Property(property, value);
        tree.AddProject("app", host, project);
        return ( await tree.Evaluate("app", Cancellation) ).PackageReferences;
    }

    private const string Library = """
        #nullable enable
        using Keryx;
        using Microsoft.AspNetCore.Mvc;
        using Rocket.Surgery.LaunchPad.Api;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Throwaway.Library;

        public static partial class GetRocket
        {
            public sealed record Request(string Name) : IRequest<Model>;

            private static ValueTask<Model> Handle(Request request, CancellationToken cancellationToken) => new(new Model($"{request.Name} rocket"));
        }

        public static partial class GetPad
        {
            public sealed record Request(string Name) : IRequest<Model>;

            private static ValueTask<Model> Handle(Request request, CancellationToken cancellationToken) => new(new Model($"{request.Name} pad"));
        }

        public sealed record Model(string Text);

        [OperationHost(Version = "2")]
        [Operation<GetRocket.Request>(Route = "{name}", Audience = ApiAudience.Public)]
        public static partial class RocketsEndpoints;

        [ApiController]
        [Operation<GetPad.Request>(Route = "{name}")]
        public partial class PadsController : ControllerBase;
        """;

    private const string App = """
        #nullable enable
        using System.Text.Json.Nodes;
        using Microsoft.AspNetCore.Hosting.Server;
        using Microsoft.AspNetCore.Hosting.Server.Features;
        using Throwaway;
        using Throwaway.Library;

        var builder = WebApplication.CreateBuilder(args);
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using var app = await builder.ConfigureDovetail();
        app.MapControllers();
        app.MapRocketsEndpoints();
        await app.StartAsync();

        using var http = new HttpClient { BaseAddress = new(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First()) };
        foreach (var path in new[] { "/api/v2/rockets/Falcon", "/api/pads/39A" })
        {
            using var response = await http.GetAsync(path);
            Console.WriteLine($"{path}: {( response.IsSuccessStatusCode ? JsonNode.Parse(await response.Content.ReadAsStringAsync())!["text"] : response.StatusCode )}");
        }

        foreach (var document in new[] { "internal", "public-v2", "v1" })
        {
            using var response = await http.GetAsync($"/openapi/{document}.json");
            Console.WriteLine($"{document}: {( response.IsSuccessStatusCode ? Operations(JsonNode.Parse(await response.Content.ReadAsStringAsync())!) : response.StatusCode )}");
        }

        await app.StopAsync();

        static string Operations(JsonNode document)
        {
            var operations = document["paths"]!.AsObject().SelectMany(path => path.Value!.AsObject().Select(operation => $"{operation.Key} {path.Key}")).ToArray();
            return operations is [] ? "nothing" : string.Join(", ", operations);
        }
        """;
}
