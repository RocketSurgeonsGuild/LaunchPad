using Hosting.Tests.Scaffolding;

using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     Access rules from packed packages: a library's requests are guarded in the application that references the library, which answers a
///     refusal with the case LaunchPad's generator wrote in the library. And what stops a build in which nobody would ask the rules: the
///     library's, when it hides the package, and the application's, when it can't see it.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkAccessRuleTests(string targetFramework)
{
    private const string Authorization = "Rocket.Surgery.LaunchPad.Authorization";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Refuse_A_Request_Of_A_Library_With_Its_Response()
    {
        using var tree = await Tree();
        tree.AddProject("app", HostModel.GenericHost, Application());
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "app", "Program.cs"), App, Cancellation);

        await tree.Build("app", Cancellation);

        await ( await tree.Run("app", Cancellation) ).Should().Contain("The answer: Unauthorized");
    }

    [Test]
    public async Task Should_Not_Build_An_Application_That_Cannot_See_The_Package()
    {
        using var tree = await Tree();
        tree.AddProject("app", HostModel.GenericHost, Application().ItemPackageReference(Authorization, ( await PackedSdk.Pack() ).Version, excludeAssets: "all"));

        await ( await Fail("build app --nologo -nodeReuse:false", tree) ).Should().Contain("error LPAD6008: library states who may send its requests (Throwaway.Library.LaunchRocket.Request)");
    }

    /// <summary>
    ///     The Razor compiler writes the component's class, in a file that is not part of the project.
    /// </summary>
    [Test]
    public async Task Should_Not_Build_A_Component_With_A_Request_Nobody_Guards()
    {
        using var tree = await Tree();
        var pages = ProjectCreator
                   .Templates.SdkCsproj(sdk: "Microsoft.NET.Sdk.Razor", targetFramework: targetFramework)
                   .ItemInclude("FrameworkReference", "Microsoft.AspNetCore.App");
        AddPackages(pages, ( await PackedSdk.Pack() ).Version);
        tree.AddProject("pages", HostModel.None, pages);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "pages", "Launches.razor"), "@code {\n    internal sealed record Request : Keryx.IRequest<string>;\n}\n", Cancellation);

        var output = await Fail("build pages --nologo -nodeReuse:false", tree);

        await output.Should().Contain("error LPAD6001: Launches.Request has no access rule");
        await output.Should().Contain("Launches.razor(2,");
    }

    [Test]
    public async Task Should_Not_Build_A_Library_That_Hides_The_Package()
    {
        using var tree = await Tree();
        await ( await Fail("build library --nologo -nodeReuse:false -p:Private=All", tree) ).Should().Contain(
            $"error LPADAUTH0001: library references {Authorization} with PrivateAssets=\"All\", which hides the package from the applications that use this library"
        );

        // The rest without a build. NuGet reads a list with either separator, whatever its case.
        string[] hiding = ["compile", "Analyzers%3B Runtime", "build%2CCompile", "%0Aall%0A"];
        string[] harmless = ["", "none", "contentfiles%3Banalyzers%3Bbuild"];
        const string check = "msbuild library -nologo -nodeReuse:false -t:_LaunchPadAuthorizationIsNotPrivate -p:Private=";
        await Task.WhenAll(hiding.Select(async assets => await ( await Fail(check + assets.Replace(" ", "", StringComparison.Ordinal), tree) ).Should().Contain("error LPADAUTH0001")));
        await Task.WhenAll(harmless.Select(assets => DotnetCli.Run(check + assets, tree.Directory, cancellationToken: Cancellation)));
        // An application hides it from nobody.
        await DotnetCli.Run($"{check}all -p:OutputType=Exe", tree.Directory, cancellationToken: Cancellation);
    }

    private static async Task<string> Fail(string command, SdkTree tree) =>
        ( await ( (Func<Task>)( () => DotnetCli.Run(command, tree.Directory, cancellationToken: Cancellation) ) ).Should().Throw<InvalidOperationException>() )!.Message;

    // A tree with a library that declares a guarded request.
    private async Task<SdkTree> Tree()
    {
        var packed = await PackedSdk.Pack();
        var tree = new SdkTree(packed, targetFramework);
        // A root namespace of its own: Dovetail writes a type into it that names the library's joints, and the application's would hide it.
        var library = HostModelShape.Project(HostModel.None, targetFramework).Property("RootNamespace", "Throwaway.Library");
        AddPackages(library, packed.Version);
        tree.AddProject("library", HostModel.None, library);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "library", "Program.cs"), Library, Cancellation);
        return tree;
    }

    private void AddPackages(ProjectCreator project, string version) =>
        project.ItemPackageReference(Authorization, version, privateAssets: "$(Private)").ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework));

    private ProjectCreator Application() =>
        HostModelShape
           .Project(HostModel.GenericHost, targetFramework)
           .ItemProjectReference("../library/library.csproj")
           .ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework));

    private const string Library = """
        #nullable enable
        using Keryx;
        using Rocket.Surgery.LaunchPad.Authorization;
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Throwaway.Library;

        public static partial class LaunchRocket
        {
            [RequireScope("rockets:write")]
            public sealed record Request : IRequest<Result>;

            public union Result(string, Unauthorized, Forbidden);

            private static Result Handle(Request request) => "launched";
        }
        """;

    private const string App = """
        #nullable enable
        using System;
        using Keryx;
        using Microsoft.Extensions.DependencyInjection;
        using Microsoft.Extensions.Hosting;
        using Throwaway;
        using Throwaway.Library;

        using var host = await Host.CreateApplicationBuilder(args).ConfigureDovetail();
        await using var scope = host.Services.CreateAsyncScope();
        var answer = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new LaunchRocket.Request());
        Console.WriteLine($"The answer: {answer.Value!.GetType().Name}");
        """;
}
