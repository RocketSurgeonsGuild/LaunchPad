using System.Text.Json;
using System.Text.RegularExpressions;
using Repository.Tests.Scaffolding;

namespace Repository.Tests.Architecture;

/// <summary>
///     An application gets only what it uses: how the packages build on each other (<see cref="PackageRules" />), and that a <c>using</c> says
///     which package a type is from. One reference is enough to undo either, and nothing else fails for it.
/// </summary>
public partial class PackageArchitectureTests
{
    private const string Prefix = PackageRules.LaunchPad;

    [Test]
    public async Task Should_Build_On_Nothing_A_Rule_Forbids(CancellationToken cancellationToken)
    {
        var graph = await PackageGraph.Read(Projects, cancellationToken);

        // It has what the packages of others bring, too.
        await graph.Chain($"{Prefix}.Scalar", static z => z == "Microsoft.OpenApi").Should().NotBeNull();
        await PackageRules.Packages.SelectMany(z => Problems(graph, z)).Should().BeEmpty();
    }

    [Test]
    public async Task Should_Have_An_Area_And_Rules_For_Every_Package() => await Unlisted(Projects, PackageRules.Packages).Should().BeEmpty();

    [Test]
    public async Task Should_Have_Every_Public_Type_In_The_Namespace_Of_Its_Package()
    {
        (string Package, string[] Types)[] all = [.. Projects.Where(z => !z.StartsWith("sdk/", StringComparison.Ordinal)).Select(z => (Path.GetFileNameWithoutExtension(z), PublicTypes(z)))];

        // Every package has public types in a file, but for the task, which isn't one.
        await all.Where(static z => z.Types.Length == 0).Select(static z => z.Package).Should().BeEquivalentTo([$"{Prefix}.Foundation.Tasks"]);
        await all.SelectMany(static z => z.Types.Where(type => !IsInNamespace(z.Package, type)).Select(type => $"{z.Package} has {type}")).Should().BeEmpty();
        await PackageRules.NamespaceExceptions
             .Where(exception => !all.Single(z => z.Package == exception.Package).Types.Any(type => PackageRules.IsInNamespace(type, exception.Name)))
             .Select(static z => $"{z.Package} has nothing in {z.Name}")
             .Should().BeEmpty();
    }

    // For each rule, a reference that breaks it. ~ is what the names of LaunchPad's packages start with.
    [Test]
    [Arguments("~.Foundation", "~.Events", "what is in foundation builds on no other area (ADR-0023)")]
    [Arguments("~.Grpc", "~.StrawberryShake", "what is in grpc builds on no other area but foundation (ADR-0023)")]
    [Arguments("~.Events", "~.Events.Producers", "what both directions of events share brings neither of them (ADR-0024)")]
    [Arguments("~.Events.AsyncApi", "Keryx", "only what receives events brings the mediator, or what receives (ADR-0024)")]
    [Arguments("~.Events.EntityFramework", "~.Events.Producers", "what both directions of events share brings neither of them (ADR-0024)")]
    [Arguments("~.Events.EntityFramework", "Keryx", "only what receives events brings the mediator, or what receives (ADR-0024)")]
    [Arguments("~.Events.Producers.SignalR", "~.Events.Consumers.AzureServiceBus", "only what receives events brings the mediator, or what receives (ADR-0024)")]
    [Arguments("~.Events.Consumers", "~.Events.Producers", "what receives events brings nothing that sends (ADR-0024)")]
    [Arguments("~.Events.Consumers.EntityFramework", "~.Events.Producers.EntityFramework", "what receives events brings nothing that sends (ADR-0024)")]
    [Arguments("~.Events.Consumers.EntityFramework", "~.Events.Producers.AzureServiceBus", "what receives events brings nothing that sends (ADR-0024)")]
    [Arguments("~.Events.Producers.AzureFunctions", "~.Events.Producers.EntityFramework", "a package of events brings no package for another technology (ADR-0024)")]
    [Arguments("~.AspNetCore", "Microsoft.AspNetCore.OpenApi", "OpenAPI documents come with their own package only (ADR-0025)")]
    [Arguments("~.Events.AsyncApi", "microsoft.aspnetcore.openapi", "OpenAPI documents come with their own package only (ADR-0025)")]
    [Arguments("~.Events.Producers", "keryx", "only what receives events brings the mediator, or what receives (ADR-0024)")]
    [Arguments("~.Foundation", "Microsoft.AspNetCore.App", "a worker doesn't get ASP.NET Core with it")]
    [Arguments("~.Foundation", "Microsoft.EntityFrameworkCore.Relational", "Microsoft.EntityFrameworkCore comes only with a package that has EntityFramework in its name (ADR-0002)")]
    [Arguments("~.Events", "Azure.Messaging.ServiceBus", "Azure.Messaging.ServiceBus comes only with a package that has AzureServiceBus in its name (ADR-0002)")]
    public async Task Should_Find_What_A_Rule_Forbids(string package, string reference, string rule)
    {
        await Broken((package, [reference]), (reference, [])).Should().Contain($"{package} breaks '{rule}': {package} -> {reference}");

        // And through a package that may be there.
        await Broken((package, ["Other"]), ("Other", ["Another"]), ("Another", [reference])).Should().Contain($"{package} breaks '{rule}': {package} -> Other -> Another -> {reference}");
    }

    // Its line says no more than its area.
    [Test]
    [Arguments("Keryx", "only what receives events brings the mediator, or what receives (ADR-0024)")]
    [Arguments("~.Events.Consumers", "only what receives events brings the mediator, or what receives (ADR-0024)")]
    [Arguments("~.Events.Producers.SignalR", "a package of events brings no package for another technology (ADR-0024)")]
    [Arguments("Microsoft.AspNetCore.App", "a worker doesn't get ASP.NET Core with it")]
    public async Task Should_Have_Rules_For_A_New_Package_Of_Events(string reference, string rule) =>
        await Problems(Graph(("~.Events.Kafka", [reference])), new(Full("~.Events.Kafka"), "eventing")).Select(Short).Should().Contain($"~.Events.Kafka breaks '{rule}': ~.Events.Kafka -> {reference}");

    [Test]
    public async Task Should_Find_What_A_Package_Does_Not_Bring_Any_More() =>
        await Broken(("~.Events.Producers.SignalR", ["~.Events", "Microsoft.AspNetCore.App"]))
             .Should().BeEquivalentTo(["~.Events.Producers.SignalR breaks 'what sends events brings the publisher (ADR-0024)': it doesn't bring ~.Events.Producers"]);

    [Test]
    public async Task Should_Find_A_Reference_That_Is_Not_In_A_Closed_List() =>
        await Broken(("~.Primitives", ["~.Primitives.Analyzers", "~.Foundation", "Humanizer.Core"]))
             .Should().BeEquivalentTo(
                  [
                      "~.Primitives breaks 'domain primitives depend on no other package but their own generator (ADR-0008)': it references ~.Foundation",
                      "~.Primitives breaks 'domain primitives depend on no other package but their own generator (ADR-0008)': it references Humanizer.Core",
                  ]
              );

    [Test]
    public async Task Should_Find_A_Package_Without_Rules_Or_In_Another_Area()
    {
        LaunchPadPackage[] listed = [new("Launch", "grpc"), new("Gone", "grpc")];
        await Unlisted(["eventing/src/Launch/Launch.csproj", "eventing/src/Landing/Landing.csproj"], listed)
             .Should().BeEquivalentTo(
                  [
                      "Landing has no line in PackageRules: give it its area, eventing, and its rules",
                      "Launch is in eventing, and PackageRules says grpc",
                      "Gone has a line in PackageRules and no project",
                  ]
              );
    }

    [Test]
    [Arguments("~.Grpc", "~.Grpc.Joints.GrpcJoint", true)]
    [Arguments("~.Grpc", "~.GrpcJoint", false)]
    [Arguments("~.Validation.Blazor", "~.Blazor.LaunchPadValidator", false)]
    [Arguments("~.Events.Producers", "~.Events.IEventPublisher", true)]
    [Arguments("~.Events.Producers.SignalR", "~.Events.EventHub", false)]
    [Arguments("~.Events.Producers", "~.Events.Consumers.AzureServiceBus.EventDelivery", false)]
    [Arguments("~.Authorization", "~.Authorization.AspNetCore.AccessRequirement", false)]
    [Arguments("~.Foundation", "~.Validation.Blazor.LaunchPadValidator", false)]
    [Arguments("~.Foundation", "~.Validation.Rules.NotEmptyAttribute", true)]
    [Arguments("~.AspNetCore", "Microsoft.Extensions.DependencyInjection.ServiceCollectionExtensions", false)]
    public async Task Should_Know_The_Namespace_Of_A_Package(string package, string type, bool isInNamespace) =>
        await IsInNamespace(Full(package), Full(type)).Should().BeEqualTo(isInNamespace);

    [Test]
    [Arguments("Sample.Launch", "Sample.Launch")]
    [Arguments("Sample.Launch<T>", "Sample.Launch<T>")]
    [Arguments("Sample.Launch<TKey, TValue>.Pad", "Sample.Launch<TKey, TValue>.Pad")]
    [Arguments("Sample.Launch.Launch() -> void", null)]
    [Arguments("Sample.Launch.Pad.get -> string!", null)]
    [Arguments("const Sample.Launch.Pad = \"A\" -> string!", null)]
    [Arguments("Sample.LaunchState.Ready = 1 -> Sample.LaunchState", null)]
    [Arguments("#nullable enable", null)]
    [Arguments("[LPAD0001]Sample.Launch", "Sample.Launch")]
    [Arguments("Sample.Launches.extension<T>(Sample.Launch<T>!)", null)]
    public async Task Should_Find_The_Types_Of_A_List_Of_Public_Api(string line, string? type) => await Types([line]).SingleOrDefault().Should().BeEqualTo(type);

    [Test]
    public async Task Should_Leave_Out_A_Type_That_Was_Removed() => await Types(["Sample.Launch", "Sample.Pad", "*REMOVED*Sample.Launch", "*REMOVED*Sample.Launch.Launch() -> void"]).Should().BeEquivalentTo(["Sample.Pad"]);

    [Test]
    public async Task Should_Fail_For_A_Line_It_Cannot_Read() => await Assert.That(static () => Types(["Sample.Launch!?"]).ToArray()).Throws<FormatException>();

    // What NuGet writes: the analyzer and the project it keeps for itself aren't in the package.
    [Test]
    public async Task Should_Read_What_A_Project_Hands_On()
    {
        using var assets = JsonDocument.Parse(
            """
            {
              "targets": {
                "net11.0": {
                  "Serilog/4.0.0": { "type": "package", "dependencies": { "Serilog.Core": "4.0.0" }, "frameworkReferences": [ "Microsoft.WindowsDesktop.App" ] },
                  "Foundation/1.0.0": { "type": "project", "dependencies": { "Ignored": "1.0.0" } }
                }
              },
              "project": {
                "restore": {
                  "frameworks": {
                    "net11.0": { "projectReferences": { "/repo/Foundation.csproj": {}, "/repo/Generator.csproj": { "privateAssets": "All" } } }
                  }
                },
                "frameworks": { "net11.0": { "dependencies": { "Serilog": {}, "Roslynator.Analyzers": { "suppressParent": "All" } },
                    "frameworkReferences": { "Microsoft.AspNetCore.App": { "privateAssets": "none" }, "Microsoft.NETCore.App": { "privateAssets": "all" } }
                  }
                }
              }
            }
            """
        );
        Dictionary<string, HashSet<string>> graph = [];

        PackageGraph.Add(graph, "Launch", assets.RootElement);

        await graph.Keys.Should().BeEquivalentTo(["Launch", "Serilog"]);
        await graph["Launch"].Should().BeEquivalentTo(["Serilog", "Foundation", "Microsoft.AspNetCore.App"]);
        await graph["Serilog"].Should().BeEquivalentTo(["Serilog.Core", "Microsoft.WindowsDesktop.App"]);
    }

    private static IReadOnlyCollection<string> Projects { get; } =
        [.. RepositoryFiles.SolutionProjects.Where(static z => z.Split('/') is [not "sample", "src", ..])];

    private static IEnumerable<string> Problems(PackageGraph graph, LaunchPadPackage package)
    {
        foreach (var rule in PackageRules.Of(package))
        {
            var breaks = $"{package.Name} breaks '{rule.Text}'";
            if (graph.Chain(package.Name, rule.Forbids) is { } chain) yield return $"{breaks}: {string.Join(" -> ", chain)}";

            foreach (var missing in rule.Brings.Where(z => !PackageRules.IsPackage(z, package.Name) && graph.Chain(package.Name, reached => PackageRules.IsPackage(reached, z)) is null)) yield return $"{breaks}: it doesn't bring {missing}";

            foreach (var other in rule.ReferencesOnly is { } only ? graph.References(package.Name).Except(only, StringComparer.OrdinalIgnoreCase) : []) yield return $"{breaks}: it references {other}";
        }
    }

    private static IEnumerable<string> Unlisted(IReadOnlyCollection<string> projects, IReadOnlyCollection<LaunchPadPackage> packages)
    {
        foreach (var project in projects)
        {
            var (name, area) = (Path.GetFileNameWithoutExtension(project), project.Split('/')[0]);
            var package = packages.SingleOrDefault(z => z.Name == name);
            if (package is null) yield return $"{name} has no line in {nameof(PackageRules)}: give it its area, {area}, and its rules";
            else if (package.Area != area) yield return $"{name} is in {area}, and {nameof(PackageRules)} says {package.Area}";
        }

        foreach (var package in packages.Where(z => projects.All(project => Path.GetFileNameWithoutExtension(project) != z.Name))) yield return $"{package.Name} has a line in {nameof(PackageRules)} and no project";
    }

    // A namespace belongs to the package whose ID is the longest part of it, so that of a package below another isn't the other's as well.
    private static bool IsInNamespace(string package, string type)
    {
        var owner = PackageRules.Packages.Select(static z => z.Name).Where(z => PackageRules.IsInNamespace(type, z)).MaxBy(static z => z.Length);
        return owner == package || PackageRules.NamespaceExceptions.Any(z => z.Package == package && PackageRules.IsInNamespace(type, z.Name) && ( owner?.Length ?? 0 ) <= z.Name.Length);
    }

    // CI fails for a public type that isn't in these files, and the commit hook adds it.
    private static string[] PublicTypes(string project) =>
    [
        .. RepositoryFiles.Tracked
                          .Where(z => Path.GetDirectoryName(z) == Path.GetDirectoryName(project) && Path.GetFileName(z) is "PublicAPI.Shipped.txt" or "PublicAPI.Unshipped.txt")
                          .SelectMany(static z => Types(RepositoryFiles.Read(z).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))),
    ];

    private static IEnumerable<string> Types(IEnumerable<string> lines)
    {
        const string Removed = "*REMOVED*";
        string[] all = [.. lines.Select(static z => z.TrimStart('\uFEFF')).Where(static z => !z.StartsWith('#') && !z.Contains(" -> ", StringComparison.Ordinal))];
        return all.Where(static z => !z.StartsWith(Removed, StringComparison.Ordinal))
                  .Except(all.Where(static z => z.StartsWith(Removed, StringComparison.Ordinal)).Select(static z => z[Removed.Length..]))
                  .Where(static z => !ExtensionBlock().IsMatch(z))
                  .Select(static z => TypeName().Match(z) is { Success: true } match ? match.Groups["type"].Value : throw new FormatException($"Neither a type nor a member: {z}"));
    }

    // The problems of the first package, in a graph of these.
    private static IEnumerable<string> Broken(params (string Package, string[] References)[] packages) =>
        Problems(Graph(packages), PackageRules.Packages.Single(z => z.Name == Full(packages[0].Package))).Select(Short);

    private static PackageGraph Graph(params (string Package, string[] References)[] packages) =>
        new(packages.ToDictionary(static z => Full(z.Package), static IReadOnlyCollection<string> (z) => [.. z.References.Select(Full)]));

    private static string Short(string text) => text.Replace(Prefix, "~", StringComparison.Ordinal);

    private static string Full(string name) => name.Replace("~", Prefix, StringComparison.Ordinal);

    // A member has its type after an arrow, and a type stands alone, after the ID of a diagnostic if it is experimental.
    [GeneratedRegex(@"^(\[\w+\])?(?<type>[\w.]+(<[\w, ]+>)?(\.\w+(<[\w, ]+>)?)*)$")]
    private static partial Regex TypeName();

    [GeneratedRegex(@"\.extension(<[\w, ]+>)?\(.*\)$")]
    private static partial Regex ExtensionBlock();
}
