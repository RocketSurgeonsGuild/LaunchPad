using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>
///     A source location that compares by its value and holds no syntax tree: a file path and spans instead of a <see cref="Location" />. A line typed
///     above it changes it, so it stays out of the models files are written from.
/// </summary>
internal sealed record LocationInfo(string FilePath, TextSpan TextSpan, LinePositionSpan LineSpan)
{
    /// <summary>No place in the source, which a diagnostic about it is reported without.</summary>
    public static LocationInfo None { get; } = new("", default, default);

    public static LocationInfo? From(Location? location) =>
        location is { IsInSource: true, SourceTree: { } tree }
            ? new LocationInfo(tree.FilePath, location.SourceSpan, location.GetLineSpan().Span)
            : null;

    /// <summary>Where that is, or <see cref="None" />, for a model that lists places.</summary>
    public static LocationInfo OrNone(Location? location) => From(location) ?? None;

    public static LocationInfo? From(ISymbol symbol) => From(symbol.Locations.FirstOrDefault());

    public static LocationInfo? From(AttributeData attribute) => From(attribute.ApplicationSyntaxReference?.GetSyntax().GetLocation());

    public Location ToLocation() => this == None ? Location.None : Location.Create(FilePath, TextSpan, LineSpan);
}

/// <summary>
///     A diagnostic to report in a later step, which compares by its value. A descriptor compares by its value and holds nothing of a compilation.
/// </summary>
internal sealed record DiagnosticInfo(DiagnosticDescriptor Descriptor, LocationInfo? Location, EquatableArray<string> Arguments)
{
    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, LocationInfo? location, params string[] arguments) =>
        new(descriptor, location, arguments.ToEquatableArray());

    public static DiagnosticInfo Create(DiagnosticDescriptor descriptor, Location? location, params string[] arguments) =>
        Create(descriptor, LocationInfo.From(location), arguments);

    public Diagnostic ToDiagnostic() =>
        Diagnostic.Create(Descriptor, Location?.ToLocation() ?? Microsoft.CodeAnalysis.Location.None, Arguments.Cast<object>().ToArray());

    /// <summary>The diagnostic at its place in a syntax tree of the compilation, where <c>#pragma warning disable</c> silences it.</summary>
    public Diagnostic ToDiagnostic(Compilation compilation) =>
        Location is { } location && compilation.SyntaxTrees.FirstOrDefault(tree => tree.FilePath == location.FilePath) is { } tree
            ? Diagnostic.Create(Descriptor, Microsoft.CodeAnalysis.Location.Create(tree, location.TextSpan), Arguments.Cast<object>().ToArray())
            : ToDiagnostic();
}
