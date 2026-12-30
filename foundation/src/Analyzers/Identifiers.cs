using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>Names as code writes them: a symbol's own name has no <c>@</c>, which one that is a keyword needs.</summary>
internal static class Identifiers
{
    /// <summary>A symbol's name in code, such as <c>@struct</c> for a type named <c>struct</c>.</summary>
    public static string Identifier(this ISymbol symbol) => Escape(symbol.Name);

    /// <summary>A name in code.</summary>
    public static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;
}
