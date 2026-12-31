using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Members;

internal static class SettableMembers
{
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
