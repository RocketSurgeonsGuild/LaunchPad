using Hosting.Tests.Scaffolding;

using Microsoft.Build.Utilities.ProjectCreation;

using Sdk.Tests.Scaffolding;

namespace Sdk.Tests;

/// <summary>
///     The JSON context an executable gets from the packed Foundation package: in a project whose name is no namespace, and written again
///     only when something it is made from changed.
/// </summary>
/// <param name="targetFramework">The target framework of the throwaway projects.</param>
[TargetFrameworks]
public class SdkJsonContextTests(string targetFramework)
{
    private const string Foundation = "Rocket.Surgery.LaunchPad.Foundation";
    private const string DependencyInjection = "Microsoft.Extensions.DependencyInjection";

    // What MSBuild says of the target when nothing it reads has changed.
    private const string Skipped = "Skipping target \"LaunchPadGenerateJsonContext\" because all output files are up-to-date";

    private static CancellationToken Cancellation => TestContext.Current!.Execution.CancellationToken;

    /// <summary>
    ///     The root namespace of a project is its name, unless the project sets it. The types have keywords for names, which metadata doesn't
    ///     mark.
    /// </summary>
    [Test]
    [Arguments("rocket-api", "rocket_api")]
    [Arguments("2fast", "_2fast")]
    public async Task Should_Write_A_Context_In_A_Project_Whose_Name_Is_No_Namespace(string name, string expected)
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        await AddContracts(tree, packed, Contracts);
        await AddApplication(tree, packed, name);

        await tree.Build(name, Cancellation);

        await ( await tree.Run(name, Cancellation) ).Trim().Should().BeEqualTo($$"""{{expected}} {"Name":"Apollo"}""");
    }

    /// <summary>
    ///     A reference that was built again is newer than the context, whose text stays the same.
    /// </summary>
    /// <param name="lists">Whether the library lists types, so that there is a context at all.</param>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Should_Not_Run_Again_Once_A_Reference_Was_Rebuilt(bool lists)
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        var contracts = lists ? Contracts : "public static class Library { public static int Value => 1; }";
        await AddContracts(tree, packed, contracts);
        await AddApplication(tree, packed, "app", """System.Console.WriteLine("started");""");
        await tree.Build("app", Cancellation);

        // a public member, so that the application is given another reference assembly
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "contracts", "Program.cs"), contracts + "\npublic static class Added { public static int Value => 2; }", Cancellation);
        await ( await Build(tree) ).Should().NotContain(Skipped);

        await ( await Build(tree) ).Should().Contain(Skipped);
        await File.Exists(Context(tree)).Should().BeEqualTo(lists);
    }

    /// <summary>
    ///     A property isn't a file, so MSBuild doesn't see it change by itself.
    /// </summary>
    [Test]
    [Arguments("RootNamespace")]
    [Arguments("LaunchPadJsonContextNamespace")]
    public async Task Should_Write_The_Context_Again_When_Its_Namespace_Changes(string property)
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        await AddContracts(tree, packed, Contracts);
        await AddApplication(tree, packed, "app", """System.Console.WriteLine("started");""");
        await tree.Build("app", Cancellation);
        await ( await File.ReadAllTextAsync(Context(tree), Cancellation) ).Should().Contain("namespace app");

        // in the project and not on the command line, which would build the reference again too
        var project = Path.Combine(tree.Directory, "app", "app.csproj");
        var text = await File.ReadAllTextAsync(project, Cancellation);
        await File.WriteAllTextAsync(project, text.Replace("</Project>", $"<PropertyGroup><{property}>Renamed</{property}></PropertyGroup></Project>"), Cancellation);
        await Build(tree);

        await ( await File.ReadAllTextAsync(Context(tree), Cancellation) ).Should().Contain("namespace Renamed");
    }

    /// <summary>
    ///     The application would compile without it, and fail at run time.
    /// </summary>
    [Test]
    public async Task Should_Write_A_Context_Again_That_Was_Deleted()
    {
        var packed = await PackedSdk.Pack();
        using var tree = new SdkTree(packed, targetFramework);
        await AddContracts(tree, packed, Contracts);
        await AddApplication(tree, packed, "app", """System.Console.WriteLine("started");""");
        await tree.Build("app", Cancellation);

        File.Delete(Context(tree));
        await Build(tree);

        await File.Exists(Context(tree)).Should().BeTrue();
        await ( await Build(tree) ).Should().Contain(Skipped);
    }

    private const string Contracts = """
        using Rocket.Surgery.LaunchPad.Foundation;

        namespace Throwaway.@event
        {
            public static class @object
            {
                [IncludeInJsonContext]
                public sealed record @class(string Name);
            }
        }
        """;

    // The context is internal, and in the namespace its name is looked up from.
    private const string App = """
        using System.Linq;
        using System.Text.Json;

        var context = typeof(Program).Assembly.GetTypes().Single(z => z.Name == "LaunchPadJsonContext");
        var options = (System.Text.Json.Serialization.JsonSerializerContext)context.GetProperty("Default").GetValue(null);
        System.Console.WriteLine(context.Namespace + " " + JsonSerializer.Serialize(new Throwaway.@event.@object.@class("Apollo"), typeof(Throwaway.@event.@object.@class), options));
        """;

    private string Context(SdkTree tree) => Path.Combine(tree.Directory, "app", "obj", "Debug", targetFramework, "LaunchPadJsonContext.g.cs");

    // Says which targets were skipped. The restore of the first build is still good.
    private static Task<string> Build(SdkTree tree) =>
        DotnetCli.Run($"build \"{Path.Combine(tree.Directory, "app", "app.csproj")}\" --nologo -nodeReuse:false --no-restore -v:detailed", tree.Directory, null, Cancellation);

    private async Task AddContracts(SdkTree tree, PackedSdk packed, string source)
    {
        tree.AddProject("contracts", HostModel.None, HostModelShape.Project(HostModel.None, targetFramework).ItemPackageReference(Foundation, packed.Version));
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, "contracts", "Program.cs"), source, Cancellation);
    }

    private async Task AddApplication(SdkTree tree, PackedSdk packed, string name, string program = App)
    {
        var application = ProjectCreator
                         .Templates.SdkCsproj(sdk: "Microsoft.NET.Sdk", targetFramework: targetFramework, outputType: "Exe")
                         // Dovetail writes its files into the root namespace as it is, so a project whose name is no namespace says where they go.
                         .Property("DovetailImportNamespace", "Application")
                         .Property("DovetailExportNamespace", "Application.Exports")
                         .ItemProjectReference("../contracts/contracts.csproj")
                         .ItemPackageReference(Foundation, packed.Version)
                         .ItemPackageReference(DependencyInjection, Repository.PackageVersion(DependencyInjection, targetFramework));
        tree.AddProject(name, HostModel.None, application);
        await File.WriteAllTextAsync(Path.Combine(tree.Directory, name, "Program.cs"), program, Cancellation);
    }
}
