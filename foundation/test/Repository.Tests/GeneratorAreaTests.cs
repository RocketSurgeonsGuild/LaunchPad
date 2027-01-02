using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Repository.Tests.Names;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     LaunchPad's generators, analyzers and code fixes are one assembly, sorted into areas (ADR-0026): a folder for each, whose name is in the
///     namespace of its files. <see cref="Areas" /> says which area may use which.
/// </summary>
public class GeneratorAreaTests
{
    private const string Folder = "foundation/src/Analyzers/";
    private const string Namespace = "Rocket.Surgery.LaunchPad.Analyzers";

    // C# files that are written into an application, and not compiled into the assembly.
    private const string Embedded = Folder + "Hosts/Sources/";

    /// <summary>Each area, and those it uses. An area comes after all it uses, so no two can depend on each other.</summary>
    private static readonly (string Name, string[] Uses)[] Areas =
    [
        ("Core", []),
        ("Mediator", ["Core"]),
        // GeneratedParts has the key the idempotency generator writes.
        ("Members", ["Core", "Mediator"]),
        ("Json", ["Core", "Mediator"]),
        ("Authorization", ["Core", "Mediator"]),
        ("Validation", ["Core", "Mediator", "Members"]),
        ("Hosts", ["Core", "Members", "Mediator", "Json", "Authorization"]),
        ("Grpc", ["Core", "Mediator", "Hosts"]),
        ("HotChocolate", ["Core", "Mediator", "Authorization", "Hosts"]),
        ("OpenApi", ["Hosts"]),
        ("Eventing", ["Core", "Json", "Authorization"]),
        ("Features", ["Core", "Mediator", "Authorization", "Validation"]),
    ];

    private static readonly Lazy<SourceFiles> Files = new(() => SourceFiles.Read(RepositoryFiles.Tracked, RepositoryFiles.SolutionProjects, RepositoryFiles.Read));

    [Test]
    public async Task Should_Use_Only_The_Areas_An_Area_May_Use() => await Problems(Files.Value).Should().BeEmpty();

    [Test]
    public async Task Should_State_Each_Area_After_Those_It_Uses()
    {
        await Areas.Select(static z => z.Name).Should().HaveDistinctItems();
        await Areas.SelectMany(static (area, index) => area.Uses.Except(Areas.Take(index).Select(static z => z.Name)).Select(used => $"{area.Name} uses {used}, which doesn't come before it")).Should().BeEmpty();
    }

    [Test]
    public async Task Should_State_No_Area_That_Is_Not_Used()
    {
        var uses = Uses(Files.Value).Select(static z => (z.Area, z.Used)).ToHashSet();

        await Areas.SelectMany(static area => area.Uses.Select(used => (area.Name, used))).Where(z => !uses.Contains(z)).Select(static z => $"{z.Name} doesn't use {z.used}").Should().BeEmpty();
        // An area without a file has no reason to be here either.
        await Areas.Select(static z => z.Name).Except(Sources(Files.Value).Select(Area)).Should().BeEmpty();
    }

    [Test]
    // by a directive
    [Arguments("Core/New.cs", "using Rocket.Surgery.LaunchPad.Analyzers.Hosts; namespace Rocket.Surgery.LaunchPad.Analyzers.Core;", "Core/New.cs:1: Core may not use Hosts")]
    // by a name that starts in the namespace both are in
    [Arguments("Core/New.cs", "namespace Rocket.Surgery.LaunchPad.Analyzers.Core;\nclass New { Eventing.EventHostAnalyzer? A; }", "Core/New.cs:2: Core may not use Eventing")]
    [Arguments("Json/New.cs", "namespace Rocket.Surgery.LaunchPad.Analyzers.Json;\nclass New { object A = new global::Rocket.Surgery.LaunchPad.Analyzers.Hosts.OperationHostAnalyzer(); }", "Json/New.cs:2: Json may not use Hosts")]
    // by an alias, and in a comment
    [Arguments("Mediator/New.cs", "using Json = Rocket.Surgery.LaunchPad.Analyzers.Json.JsonContextManifestGenerator; namespace Rocket.Surgery.LaunchPad.Analyzers.Mediator;", "Mediator/New.cs:1: Mediator may not use Json")]
    [Arguments("Members/New.cs", "namespace Rocket.Surgery.LaunchPad.Analyzers.Members;\n/// <summary><see cref=\"Validation.ValidatorGenerator\" /></summary>\nclass New;", "Members/New.cs:2: Members may not use Validation")]
    // by a member whose type nobody names
    [Arguments("Grpc/New.cs", "using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations; namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;\nclass New { object A(OperationModel operation) => operation.AccessRules.Length; bool B(OperationModel operation) => operation.AccessRules[0].Kind == default; }", "Grpc/New.cs:2: Grpc may not use Authorization")]
    [Arguments("Grpc/New.cs", "using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations; namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;\nclass New { bool A(HostModel<OperationModel> host) => host.Operations.Any(o => !o.AccessRules.IsEmpty); }", "Grpc/New.cs:2: Grpc may not use Authorization")]
    [Arguments("Grpc/New.cs", "using Rocket.Surgery.LaunchPad.Analyzers.Hosts.Operations; namespace Rocket.Surgery.LaunchPad.Analyzers.Grpc;\nclass New { OperationAuthorization A() => new(default, default, default, false, new([new(default, default, true)])); }", "Grpc/New.cs:2: Grpc may not use Authorization")]
    // a file that is in no area, and one whose namespace is that of another
    [Arguments("New.cs", "namespace Rocket.Surgery.LaunchPad.Analyzers;", "New.cs: is in the folder of no area")]
    [Arguments("Events/New.cs", "namespace Rocket.Surgery.LaunchPad.Analyzers.Events;", "Events/New.cs: is in the folder of no area")]
    [Arguments("Hosts/Http/New.cs", "namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;", "Hosts/Http/New.cs: has the namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts and not Rocket.Surgery.LaunchPad.Analyzers.Hosts.Http")]
    [Arguments("Core/New.cs", "class New;", "Core/New.cs: has no namespace and not Rocket.Surgery.LaunchPad.Analyzers.Core")]
    // what it may use
    [Arguments("Hosts/New.cs", "using Rocket.Surgery.LaunchPad.Analyzers.Core; using Rocket.Surgery.LaunchPad.Analyzers.Json; namespace Rocket.Surgery.LaunchPad.Analyzers.Hosts;", null)]
    public async Task Should_Say_What_A_File_Does_Wrong(string file, string text, string? problem)
    {
        string[] expected = problem is null ? [] : [problem];
        await Problems(Files.Value.Add(Folder + file, text), Folder + file).Should().BeEquivalentTo(expected);
    }

    // What is wrong in all files, or in one.
    private static IEnumerable<string> Problems(SourceFiles files, string? only = null)
    {
        foreach (var path in files.All.Keys.Where(z => IsSource(z) && ( only is null || z == only ) && !Areas.Any(area => area.Name == Area(z)))) yield return $"{path[Folder.Length..]}: is in the folder of no area";
        foreach (var path in Sources(files, only))
        {
            var expected = $"{Namespace}.{Path.GetDirectoryName(path[Folder.Length..])!.Replace(Path.DirectorySeparatorChar, '.')}";
            var root = CSharpSyntaxTree.ParseText(files.All[path]).GetRoot();
            var declared = root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().Select(static z => z.Name.ToString()).FirstOrDefault();
            if (declared != expected) yield return $"{path[Folder.Length..]}: has {( declared is null ? "no namespace" : "the namespace " + declared )} and not {expected}";
        }

        foreach (var (path, line, area, used) in Uses(files, only))
        {
            if (!Areas.Single(z => z.Name == area).Uses.Contains(used)) yield return $"{path[Folder.Length..]}:{line}: {area} may not use {used}";
        }
    }

    // Each area a file uses besides its own, once, with the first line that does.
    private static IEnumerable<(string Path, int Line, string Area, string Used)> Uses(SourceFiles files, string? only = null)
    {
        var compilation = GeneratorNames.Compile(files, files.Projects.Single(static z => z.Path.StartsWith(Folder, StringComparison.Ordinal)));
        var sources = Sources(files, only).ToHashSet(StringComparer.Ordinal);
        return compilation
              .SyntaxTrees
              .Where(tree => sources.Contains(tree.FilePath))
              .AsParallel()
              .AsOrdered()
              .WithDegreeOfParallelism(4)
              .SelectMany(
                   tree =>
                   {
                       var model = compilation.GetSemanticModel(tree);
                       var area = Area(tree.FilePath);
                       return tree
                             .GetRoot()
                             .DescendantNodes(descendIntoTrivia: true)
                             .OfType<ExpressionSyntax>()
                             .SelectMany(expression => Named(model, expression).Select(used => (expression, used)))
                             .Where(z => z.used != area)
                             .DistinctBy(static z => z.used)
                             .Select(z => (tree.FilePath, tree.GetLineSpan(z.expression.Span).StartLinePosition.Line + 1, area, z.used))
                             .ToArray();
                   }
               );
    }

    // The areas of what an expression names, a namespace, a type or a member, and of what it answers, also where the code names no type.
    private static IEnumerable<string> Named(SemanticModel model, ExpressionSyntax expression)
    {
        var info = model.GetSymbolInfo(expression);
        var answer = model.GetTypeInfo(expression);
        return ( info.Symbol is { } symbol ? [symbol] : info.CandidateSymbols )
              .SelectMany(
                   static z => z switch
                   {
                       INamespaceSymbol space => [space],
                       ITypeSymbol type => NamespacesOf(type),
                       IPropertySymbol or IFieldSymbol or IMethodSymbol or IEventSymbol => [z.ContainingNamespace],
                       _ => Array.Empty<INamespaceSymbol?>(),
                   }
               )
              .Concat(new[] { answer.Type, answer.ConvertedType }.OfType<ITypeSymbol>().SelectMany(NamespacesOf))
              .Select(static z => z?.ToDisplayString())
              .OfType<string>()
              .Where(static z => z.StartsWith(Namespace + ".", StringComparison.Ordinal))
              .Select(static z => z[( Namespace.Length + 1 )..].Split('.')[0])
              .Distinct();
    }

    private static IEnumerable<INamespaceSymbol?> NamespacesOf(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => NamespacesOf(array.ElementType),
            INamedTypeSymbol named => [named.ContainingNamespace, .. named.TypeArguments.SelectMany(NamespacesOf)],
            _ => [],
        };

    private static bool IsSource(string path) => path.StartsWith(Folder, StringComparison.Ordinal) && path.EndsWith(".cs", StringComparison.Ordinal);

    private static IEnumerable<string> Sources(SourceFiles files, string? only = null) =>
        files.All.Keys.Where(z => ( only is null || z == only ) && IsSource(z) && !z.StartsWith(Embedded, StringComparison.Ordinal) && Areas.Any(area => area.Name == Area(z)));

    // The folder a file is in, or its own name when it is in none.
    private static string Area(string path) => path[Folder.Length..].Split('/')[0];
}
