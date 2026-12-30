using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers;

internal static class SymbolExtensions
{
    /// <summary>The type from the global namespace on: <c>global::System.Uri</c>, or its keyword.</summary>
    public static string FullyQualified(this ITypeSymbol symbol) => symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>The same with the <c>?</c> of each reference type that can be null.</summary>
    public static string FullyQualifiedNullable(this ITypeSymbol symbol) => symbol.ToDisplayString(NullableFormat);

    private static readonly SymbolDisplayFormat NullableFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>The instance properties a type declares that have a setter and aren't excluded from generation.</summary>
    public static IEnumerable<IPropertySymbol> SettableProperties(this ITypeSymbol type) =>
        type
           .GetMembers()
           .OfType<IPropertySymbol>()
           .Where(static z => z is { IsStatic: false, IsIndexer: false, IsReadOnly: false } && !InheritFromMembers.IsExcludedFromGeneration(z));
}
