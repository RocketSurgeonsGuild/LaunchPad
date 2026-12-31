using Microsoft.CodeAnalysis;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>Which types are <c>[Obsolete]</c>, and which types a file can't name without the compiler's warning.</summary>
internal static class ObsoleteTypes
{
    /// <summary>
    ///     The <c>[Obsolete]</c> on a type or the nearest type it is nested in, as <c>GetRocket.Request</c> in an obsolete <c>GetRocket</c> warns as
    ///     well. The operation of such a request is deprecated.
    /// </summary>
    public static AttributeData? Find(INamedTypeSymbol type)
    {
        foreach (var around in ContainingTypes.SelfAndAround(type))
        {
            if (around.GetAttributes().FirstOrDefault(a => a.AttributeClass.Is(KnownNames.ObsoleteAttribute)) is { } obsolete) return obsolete;
        }

        return null;
    }

    /// <summary>
    ///     Whether a server that names a type and its members gets the compiler's obsolete warnings: too often does no harm, as they are only turned
    ///     off in the generated file.
    /// </summary>
    public static bool Names(ITypeSymbol type) =>
        MentionsObsolete(type)
     || SelfAndBases(type).SelectMany(t => t.GetMembers()).Any(member => IsObsolete(member) || member is IPropertySymbol property && MentionsObsolete(property.Type) || member is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor && constructor.Parameters.Any(static p => MentionsObsolete(p.Type)))
     || type is INamedTypeSymbol named && named.TypeArguments.Any(Names);

    private static bool MentionsObsolete(ITypeSymbol type) =>
        type switch
        {
            IArrayTypeSymbol array => MentionsObsolete(array.ElementType),
            INamedTypeSymbol named => Find(named) is { } || named.TypeArguments.Any(MentionsObsolete),
            _ => false,
        };

    private static IEnumerable<ITypeSymbol> SelfAndBases(ITypeSymbol type)
    {
        for (var current = type; current is { SpecialType: SpecialType.None }; current = current.BaseType) yield return current;
    }

    private static bool IsObsolete(ISymbol symbol) => symbol.GetAttributes().Any(a => a.AttributeClass.Is(KnownNames.ObsoleteAttribute));
}
