using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>A feature of LaunchPad a project can turn off with <c>LaunchPadEnable{Feature}=false</c>. Each is on unless the project says so.</summary>
[Flags]
internal enum Feature
{
    None = 0,
    AspNetCore = 1 << 0,
    AspNetCoreMvc = 1 << 1,
    Grpc = 1 << 2,
    HotChocolate = 1 << 3,
    OpenApi = 1 << 4,
    Validation = 1 << 5,
    Authorization = 1 << 6,
    Events = 1 << 7,
    EventsAzureServiceBus = 1 << 8,
    Idempotency = 1 << 9,
    Members = 1 << 10,
    JsonContexts = 1 << 11,
    Primitives = 1 << 12,
}

/// <summary>Which features a project turned off.</summary>
/// <remarks>
///     The build says so with a preprocessor symbol for each (<c>LAUNCHPAD_NO_VALIDATION</c>) and not with a property the compiler can see: a generator
///     gets the properties only after it read the types of the project, and a syntax tree has the symbols it was parsed with. So a generator of a
///     feature that is off reads nothing.
/// </remarks>
internal static class Features
{
    private const string Prefix = "LAUNCHPAD_NO_";

    private static readonly ConditionalWeakTable<ParseOptions, StrongBox<Feature>> OffIn = new();

    /// <summary>The symbol that turns a feature off.</summary>
    public static string SymbolOf(Feature feature) => Prefix + feature.ToString().ToUpperInvariant();

    /// <summary>The MSBuild property that does.</summary>
    public static string PropertyOf(Feature feature) => "LaunchPadEnable" + feature;

    /// <summary>The features that are off in the project of a syntax tree.</summary>
    public static Feature Off(this SyntaxTree? tree) => tree is { } ? OffIn.GetValue(tree.Options, static z => new(Read(z))).Value : Feature.None;

    /// <summary>The features that are off in a project.</summary>
    public static Feature Off(this Compilation compilation) => compilation.SyntaxTrees.FirstOrDefault().Off();

    /// <summary>Whether the project of a declaration has a feature, for the predicate of a generator: ask it last, as it is asked about every node.</summary>
    public static bool Has(this SyntaxNode node, Feature feature) => ( node.SyntaxTree.Off() & feature ) == 0;

    /// <summary>Whether a project has a feature.</summary>
    public static bool Has(this Compilation compilation, Feature feature) => ( compilation.Off() & feature ) == 0;

    private static Feature Read(ParseOptions options) =>
        options.PreprocessorSymbolNames.Where(static z => z.StartsWith(Prefix, StringComparison.Ordinal))
               .Aggregate(Feature.None, static (off, symbol) => Enum.TryParse<Feature>(symbol.Substring(Prefix.Length), true, out var feature) ? off | feature : off);
}
