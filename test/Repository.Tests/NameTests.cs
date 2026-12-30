using Repository.Tests.Names;
using Repository.Tests.Scaffolding;

namespace Repository.Tests;

/// <summary>
///     The generators and analyzers, the templates and the SDK know LaunchPad's packages, assemblies and types by their names. Where a name is wrong
///     they do nothing: no diagnostic, no template, or a package that doesn't exist.
/// </summary>
public class NameTests
{
    private static readonly Lazy<SourceFiles> Files = new(() => SourceFiles.Read(RepositoryFiles.Tracked, RepositoryFiles.SolutionProjects, RepositoryFiles.Read));
    private static readonly Lazy<KnownNames> Known = new(() => KnownNames.Read(Files.Value));
    private static readonly Lazy<NameLookup[]> Lookups = new(() => [.. Collect(Files.Value).Distinct()]);

    [Test]
    public async Task Should_Look_Up_Only_Names_That_Exist() => await Wrong(Lookups.Value).Should().BeEmpty();

    [Test]
    public async Task Should_List_Only_Types_Of_Other_Libraries_That_Are_Looked_Up()
    {
        var lookedUp = Lookups.Value.Where(z => z.Use == NameUse.ShortType).Select(z => z.Name).ToHashSet(StringComparer.Ordinal);

        await OtherLibraries.Types.Where(z => !lookedUp.Contains(z) || Known.Value.IsShortName(z)).Should().BeEmpty();
    }

    /// <summary>
    ///     A name of every kind, and those that are written outside the shared constants, so that a change to how the names are read doesn't lose one.
    /// </summary>
    [Test]
    [Arguments(NameUse.Assembly, "Rocket.Surgery.LaunchPad.Scalar", "JsonOptionsUsage.cs")]
    [Arguments(NameUse.Type, "Rocket.Surgery.LaunchPad.Events.IReceivedEvent", "JsonContextManifestGenerator.cs")]
    [Arguments(NameUse.Namespace, "Rocket.Surgery.LaunchPad.Events", "FunctionReader.cs")]
    [Arguments(NameUse.Package, "Rocket.Surgery.LaunchPad.Foundation.Events.Receiving", "EventModels.cs")]
    [Arguments(NameUse.Assembly, "Rocket.Surgery.LaunchPad.Foundation.Events.Receiving", "Rocket.Surgery.LaunchPad.Foundation.Templates.targets")]
    [Arguments(NameUse.Package, "Rocket.Surgery.LaunchPad.Foundation.Events.Receiving", "Rocket.Surgery.LaunchPad.Detection.Events.targets")]
    [Arguments(NameUse.Assembly, "Rocket.Surgery.LaunchPad.Foundation", "JsonContextManifest.cs")]
    [Arguments(NameUse.Assembly, "Rocket.Surgery.LaunchPad.NodaTime", "PrimitiveSymbols.cs")]
    [Arguments(NameUse.Type, "Rocket.Surgery.LaunchPad.Foundation.PreconditionFailed", "UnionResults.cs")]
    [Arguments(NameUse.ShortType, "JsonContextTypeAttribute", "JsonContextManifest.cs")]
    [Arguments(NameUse.ShortType, "SystemJsonTextJoint", "JsonOptionsUsage.cs")]
    [Arguments(NameUse.ShortType, "NotEmptyAttribute", "SchemaRules.cs")]
    [Arguments(NameUse.ShortType, "GenerationIgnoreAttribute", "SymbolExtensions.cs")]
    [Arguments(NameUse.ShortType, "IOptionalTracking", "HostReader.cs")]
    [Arguments(NameUse.ShortType, "IDomainPrimitive", "PrimitiveSymbols.cs")]
    [Arguments(NameUse.ShortType, "CurrencyCodeAttribute", "PrimitiveSymbols.cs")]
    [Arguments(NameUse.Switch, "Rocket.Surgery.LaunchPad.AspNetCore.KeepJsonReflection", "JsonOptionsUsage.cs")]
    [Arguments(NameUse.File, "Rocket.Surgery.LaunchPad.Detection.targets", "Rocket.Surgery.LaunchPad.Mirror.props")]
    public async Task Should_Find_A_Name(object use, string name, string file) => await Lookups.Value.Where(z => z.Use == (NameUse)use && z.Name == name && Path.GetFileName(z.File) == file).Should().NotBeEmpty();

    [Test]
    // the condition of a template
    [Arguments(
        "Rocket.Surgery.LaunchPad.Foundation.Templates.targets",
        "Keryx;Rocket.Surgery.LaunchPad.Foundation.Events.Receiving",
        "Keryx;Rocket.Surgery.LaunchPad.Foundation.Events.Received",
        "References of <_LaunchPadFoundationKeryxHostTemplate Include=\"LaunchPadInboxBehavior\"> looks up the assembly Rocket.Surgery.LaunchPad.Foundation.Events.Received: no project of the solution makes an assembly with that name"
    )]
    // the SDK's detection: a package it adds, and one it looks for
    [Arguments(
        "Rocket.Surgery.LaunchPad.Detection.targets",
        "Include=\"Rocket.Surgery.LaunchPad.Scalar\"",
        "Include=\"Rocket.Surgery.LaunchPad.Scalars\"",
        "Include of <DovetailSdkImplicitPackageReference> looks up the package Rocket.Surgery.LaunchPad.Scalars: no project of the solution makes a package with that ID"
    )]
    [Arguments(
        "Rocket.Surgery.LaunchPad.Detection.Events.targets",
        "'Identity', 'Rocket.Surgery.LaunchPad.SignalR'",
        "'Identity', 'Rocket.Surgery.LaunchPad.Signals'",
        "Condition of <_LaunchPadEventTransport Include=\"SignalR\"> looks up the package Rocket.Surgery.LaunchPad.Signals: no project of the solution makes a package with that ID"
    )]
    // a generator: an assembly, a type, a type of another package than the one its message names, and a namespace beside a type's name
    [Arguments("JsonOptionsUsage.cs", "\"Rocket.Surgery.LaunchPad.Scalar\"", "\"Rocket.Surgery.LaunchPad.Scalars\"", "looks up the assembly Rocket.Surgery.LaunchPad.Scalars: no project")]
    [Arguments("EventModels.cs", "Namespace + \".Outcome\"", "Namespace + \".Outcomes\"", "looks up Rocket.Surgery.LaunchPad.Events.Outcomes: no project of the solution has a package, an assembly, a namespace or a type with that name")]
    [Arguments(
        "EventModels.cs",
        "ReceivingPackage = \"Rocket.Surgery.LaunchPad.Foundation.Events.Receiving\"",
        "ReceivingPackage = \"Rocket.Surgery.LaunchPad.Foundation.Events\"",
        "looks up the type Rocket.Surgery.LaunchPad.Events.Received`1: it is in Rocket.Surgery.LaunchPad.Foundation.Events.Receiving, not in Rocket.Surgery.LaunchPad.Foundation.Events"
    )]
    [Arguments(
        "FunctionReader.cs",
        "== \"Rocket.Surgery.LaunchPad.Events\"",
        "== \"Rocket.Surgery.LaunchPad.Validation\"",
        "looks up the type IReceivedEvent: no project of the solution has that type in the namespace Rocket.Surgery.LaunchPad.Validation"
    )]
    // the name of a type alone, and one without how many type parameters the type has
    [Arguments("HostReader.cs", "Name: \"IOptionalTracking\"", "Name: \"IOptionalTracked\"", "looks up the short name IOptionalTracked: no project of the solution has a type with that name")]
    [Arguments(
        "JsonContextManifestGenerator.cs",
        "\"Rocket.Surgery.LaunchPad.Foundation.CursorPage`1\"",
        "\"Rocket.Surgery.LaunchPad.Foundation.CursorPage\"",
        "looks up Rocket.Surgery.LaunchPad.Foundation.CursorPage: no project of the solution has"
    )]
    // a type that is looked for in an assembly it isn't in
    [Arguments(
        "PrimitivesReferenceAnalyzer.cs",
        "PrimitivesAssembly = \"Rocket.Surgery.LaunchPad.Primitives\"",
        "PrimitivesAssembly = \"Rocket.Surgery.LaunchPad.Foundation\"",
        "it is in Rocket.Surgery.LaunchPad.Primitives, not in Rocket.Surgery.LaunchPad.Foundation"
    )]
    public async Task Should_Say_Where_A_Wrong_Name_Is_Used(string file, string right, string wrong, string message)
    {
        var path = Files.Value.All.Keys.Single(z => Path.GetFileName(z) == file);
        await Files.Value.All[path].Should().Contain(right);

        var found = Wrong(Collect(Files.Value.With(path, text => text.Replace(right, wrong, StringComparison.Ordinal)), path));

        await found.Should().Contain(z => z.StartsWith($"{path}:", StringComparison.Ordinal) && z.Contains(message, StringComparison.Ordinal));
    }

    private static IEnumerable<NameLookup> Collect(SourceFiles files, string? only = null) =>
        GeneratorNames.Collect(files, only).Concat(BuildNames.Collect(files, only));

    private static string[] Wrong(IEnumerable<NameLookup> lookups) =>
    [
        .. from lookup in lookups.Distinct()
           let missing = Known.Value.Missing(lookup)
           where missing is not null
           select $"{lookup.File}:{lookup.Line}: {lookup.Where} looks up {Kind(lookup.Use)}{lookup.Name}: {missing}",
    ];

    private static string Kind(NameUse use) => use switch { NameUse.Unknown => "", NameUse.ShortType => "the short name ", NameUse.Package => throw new NotImplementedException(), NameUse.Assembly => throw new NotImplementedException(), NameUse.Namespace => throw new NotImplementedException(), NameUse.Type => throw new NotImplementedException(), NameUse.Switch => throw new NotImplementedException(), NameUse.File => throw new NotImplementedException(), _ => $"the {use.ToString().ToLowerInvariant()} " };
}
