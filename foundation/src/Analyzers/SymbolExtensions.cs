using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers;

internal static class SymbolExtensions
{
    /// <summary>The type from the global namespace on: <c>global::System.Uri</c>, or its keyword.</summary>
    public static string FullyQualified(this ITypeSymbol symbol) => symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>The same with the <c>?</c> of each reference type that can be null.</summary>
    public static string FullyQualifiedNullable(this ITypeSymbol symbol) => symbol.ToDisplayString(NullableFormat);

    /// <summary>The format of <see cref="FullyQualifiedNullable" />.</summary>
    public static readonly SymbolDisplayFormat NullableFormat =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    /// <summary>
    ///     The type as the <c>cref</c> of a comment names it: with braces for the brackets, and by the type parameters of a generic type, as only
    ///     the declaration has a comment.
    /// </summary>
    public static string Cref(this ITypeSymbol symbol) => symbol.OriginalDefinition.FullyQualified().Replace('<', '{').Replace('>', '}');

    /// <summary>Whether the type is a value that can't be null: a struct or an enum, but no <c>int?</c>.</summary>
    public static bool IsValueWithoutNull(this ITypeSymbol symbol) => symbol.IsValueType && symbol.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T;

    /// <summary>
    ///     The instance properties a type declares that have a setter and a name of their own (one it declares for an interface has none), and
    ///     aren't excluded from generation.
    /// </summary>
    public static IEnumerable<IPropertySymbol> SettableProperties(this ITypeSymbol type) =>
        type
           .GetMembers()
           .OfType<IPropertySymbol>()
           .Where(static z => z is { IsStatic: false, IsIndexer: false, IsReadOnly: false, CanBeReferencedByName: true } && !InheritFromMembers.IsExcludedFromGeneration(z));
}
