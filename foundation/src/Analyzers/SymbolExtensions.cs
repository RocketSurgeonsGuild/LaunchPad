using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers;

internal static class SymbolExtensions
{
    public static SyntaxList<UsingDirectiveSyntax> AddDistinctUsingStatements(
        this SyntaxList<UsingDirectiveSyntax> usingDirectiveSyntax,
        SyntaxList<UsingDirectiveSyntax> namespaces
    )
    {
        foreach (var additionalUsing in namespaces)
        {
            if (ContainsUsing(usingDirectiveSyntax, additionalUsing.Name?.ToString())) continue;
            usingDirectiveSyntax = usingDirectiveSyntax.Add(additionalUsing);
        }

        return usingDirectiveSyntax;
    }

    private static bool ContainsUsing(SyntaxList<UsingDirectiveSyntax> usingDirectiveSyntax, string? name)
    {
        foreach (var usingDirective in usingDirectiveSyntax)
        {
            if (usingDirective.Name?.ToString() == name) return true;
        }

        return false;
    }

    /// <summary>The instance properties a type declares that have a setter and aren't excluded from generation.</summary>
    public static IEnumerable<IPropertySymbol> SettableProperties(this ITypeSymbol type) =>
        type
           .GetMembers()
           .OfType<IPropertySymbol>()
           .Where(static z => z is { IsStatic: false, IsIndexer: false, IsReadOnly: false } && !InheritFromMembers.IsExcludedFromGeneration(z));
}
