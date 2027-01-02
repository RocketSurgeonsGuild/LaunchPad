using Microsoft.Build.Utilities.ProjectCreation;
using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     The off switches of LaunchPad's features from packed packages (<c>LaunchPadEnable{Feature}=false</c>): the properties reach the generators and
///     the templates, and a project that uses a feature it turned off doesn't build.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkFeatureTests(string targetFramework)
{
    private const string Primitives = "Rocket.Surgery.LaunchPad.Primitives";

    private static readonly string[] Features =
        ["AspNetCoreMvc", "Grpc", "HotChocolate", "OpenApi", "Validation", "Authorization", "Events", "Idempotency", "Members", "JsonContexts", "Primitives"];

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    [Test]
    public async Task Should_Build_An_Application_Without_Any_Feature_And_No_Use_Of_One()
    {
        using var tree = await Tree();
        await tree.Build("app", Cancellation);

        // Only Minimal API is on. The templates a joint calls are still there, and call what is empty.
        string[] written = [.. Directory.EnumerateFiles(Path.Combine(tree.Directory, "app", "obj"), "*.cs", SearchOption.AllDirectories).Select(static z => Path.GetFileName(z)!)];
        await written.Should().Contain(static z => z.Contains("LaunchPadKeryxJoint", StringComparison.Ordinal));
        string[] off = ["LaunchPadValidator", "LaunchPadNotificationValidator", "LaunchPadIdempotencyBehavior", "LaunchPadJsonContext", "LaunchPadPrimitives"];
        await written.Where(z => off.Any(name => z.Contains(name, StringComparison.Ordinal))).Should().BeEmpty();

        // The same application, with a use of two features.
        await File.AppendAllTextAsync(
            Path.Combine(tree.Directory, "app", "Program.cs"),
            """

            [Rocket.Surgery.LaunchPad.Validation.Rules.Validate]
            public partial record Pad([property: Rocket.Surgery.LaunchPad.Validation.Rules.NotEmpty] string Site);

            [Rocket.Surgery.LaunchPad.Primitives.StrongId<System.Guid>]
            public readonly partial record struct PadId;
            """,
            Cancellation
        );
        var output = await Fail("build app --nologo -nodeReuse:false", tree);

        await output.Should().Contain("error LPAD7001: Pad uses validation, and LaunchPadEnableValidation is false in this project");
        await output.Should().Contain("error LPAD2027: 'PadId' is a domain primitive, and LaunchPadEnablePrimitives is false in this project");
    }

    /// <summary>The SDK leaves MVC out of a native AOT application, which says nothing about the controllers of a project that references it itself.</summary>
    [Test]
    [Arguments("PublishAot", "true", false)]
    [Arguments("LaunchPadEnableAspNetCoreMvc", "false", true)]
    public async Task Should_Turn_Generators_Off_Only_Where_The_Project_Says_So(string property, string value, bool isOff)
    {
        using var tree = new SdkTree(await PackedSdk.Pack(), targetFramework);
        tree.AddProject("app", HostModel.AspNetCore, HostModelShape.Project(HostModel.AspNetCore, targetFramework).Property(property, value));

        var symbols = await DotnetCli.Run("msbuild app -nologo -restore -nodeReuse:false -t:ResolveAssemblyReferences -getProperty:DefineConstants", tree.Directory, cancellationToken: Cancellation);

        await symbols.Contains("LAUNCHPAD_NO_ASPNETCOREMVC", StringComparison.Ordinal).Should().BeEqualTo(isOff);
    }

    /// <summary>
    ///     The generators of a feature for another library are on where that library is among the references, whoever brought it: here another project,
    ///     the ASP.NET Core application itself, and the package the SDK adds to it.
    /// </summary>
    [Test]
    public async Task Should_Turn_Generators_On_Where_Their_Library_Is_Referenced()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        tree.AddProject("library", HostModel.None, HostModelShape.Project(HostModel.None, targetFramework).ItemPackageReference("HotChocolate.AspNetCore", Repository.PackageVersion("HotChocolate.AspNetCore", targetFramework)))
            .AddProject("worker", HostModel.GenericHost, Worker())
            .AddProject("graphql", HostModel.GenericHost, Worker().ItemProjectReference("../library/library.csproj"))
            .AddProject("web", HostModel.AspNetCore);

        await ( await Without("worker") ).Should().BeEquivalentTo(["ASPNETCORE", "ASPNETCOREMVC", "GRPC", "HOTCHOCOLATE", "OPENAPI", "AUTHORIZATION", "IDEMPOTENCY"]);
        await ( await Without("graphql") ).Should().NotContain("HOTCHOCOLATE").And.Contain("GRPC");
        await ( await Without("web") ).Should().BeEquivalentTo(["GRPC", "HOTCHOCOLATE", "AUTHORIZATION", "IDEMPOTENCY"]);

        ProjectCreator Worker() => HostModelShape.Project(HostModel.GenericHost, targetFramework).ItemPackageReference("Rocket.Surgery.LaunchPad.Foundation", packed.Version);

        async Task<string[]> Without(string project)
        {
            const string prefix = "LAUNCHPAD_WITHOUT_";
            var symbols = await DotnetCli.Run($"msbuild {project} -nologo -restore -nodeReuse:false -t:ResolveAssemblyReferences -getProperty:DefineConstants", tree.Directory, cancellationToken: Cancellation);
            return [.. symbols.Trim().Split(';').Where(static z => z.StartsWith(prefix, StringComparison.Ordinal)).Select(static z => z[prefix.Length..])];
        }
    }

    private async Task<SdkTree> Tree()
    {
        var packed = await PackedSdk.Pack();
        var tree = new SdkTree(packed, targetFramework);
        var project = HostModelShape
                     .Project(HostModel.AspNetCore, targetFramework)
                     .ItemPackageReference("Keryx", Repository.PackageVersion("Keryx", targetFramework))
                     .ItemPackageReference(Primitives, packed.Version);
        foreach (var feature in Features) project.Property($"LaunchPadEnable{feature}", "false");
        return tree.AddProject("app", HostModel.AspNetCore, project);
    }

    private static async Task<string> Fail(string command, SdkTree tree) =>
        ( await ( (Func<Task>)( () => DotnetCli.Run(command, tree.Directory, cancellationToken: Cancellation) ) ).Should().Throw<InvalidOperationException>() )!.Message;
}
