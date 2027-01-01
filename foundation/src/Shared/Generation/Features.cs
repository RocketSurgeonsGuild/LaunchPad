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

/// <summary>Which features a project has: those it didn't turn off and, where a feature is for another library, references that library for.</summary>
/// <remarks>
///     The build says so with a preprocessor symbol for each (<c>LAUNCHPAD_NO_VALIDATION</c>) and not with a property the compiler can see: a generator
///     gets the properties only after it read the types of the project, and a syntax tree has the symbols it was parsed with. So a generator of a
///     feature that is off reads nothing. A feature whose library the project doesn't reference has another symbol (<c>LAUNCHPAD_WITHOUT_GRPC</c>),
///     as that is no mistake of a project that uses it: what it declares is reported as it is without the library.
/// </remarks>
internal static class Features
{
    private const string OffPrefix = "LAUNCHPAD_NO_";
    private const string WithoutPrefix = "LAUNCHPAD_WITHOUT_";

    private static readonly ConditionalWeakTable<ParseOptions, StrongBox<(Feature TurnedOff, Feature Without)>> ReadOf = new();

    /// <summary>The symbol that turns a feature off.</summary>
    public static string SymbolOf(Feature feature) => OffPrefix + feature.ToString().ToUpperInvariant();

    /// <summary>The symbol of a feature whose library the project doesn't reference.</summary>
    public static string WithoutSymbolOf(Feature feature) => WithoutPrefix + feature.ToString().ToUpperInvariant();

    /// <summary>The MSBuild property that does.</summary>
    public static string PropertyOf(Feature feature) => "LaunchPadEnable" + feature;

    /// <summary>The features a project turned off itself. What it uses of one is an error.</summary>
    public static Feature TurnedOff(this Compilation compilation) => Of(compilation.SyntaxTrees.FirstOrDefault()).TurnedOff;

    /// <summary>Whether the project of a declaration has a feature, for the predicate of a generator: ask it last, as it is asked about every node.</summary>
    public static bool Has(this SyntaxNode node, Feature feature) => Has(node.SyntaxTree, feature);

    /// <summary>Whether a project has a feature.</summary>
    public static bool Has(this Compilation compilation, Feature feature) => Has(compilation.SyntaxTrees.FirstOrDefault(), feature);

    private static bool Has(SyntaxTree? tree, Feature feature)
    {
        var (turnedOff, without) = Of(tree);
        return ( ( turnedOff | without ) & feature ) == 0;
    }

    private static (Feature TurnedOff, Feature Without) Of(SyntaxTree? tree) =>
        tree is { } ? ReadOf.GetValue(tree.Options, static z => new((Read(z, OffPrefix), Read(z, WithoutPrefix)))).Value : default;

    private static Feature Read(ParseOptions options, string prefix) =>
        options.PreprocessorSymbolNames.Where(z => z.StartsWith(prefix, StringComparison.Ordinal))
               .Aggregate(Feature.None, (features, symbol) => Enum.TryParse<Feature>(symbol[prefix.Length..], true, out var feature) ? features | feature : features);
}
