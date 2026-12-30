using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>Names as code writes them: a symbol's own name has no <c>@</c>, which one that is a keyword needs.</summary>
internal static class Identifiers
{
    // Without the @ of a namespace that is a keyword (My.@event), which is not part of its name in metadata.
    private static readonly SymbolDisplayFormat MetadataFormat = new(typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces);

    /// <summary>A symbol's name in code, such as <c>@struct</c> for a type named <c>struct</c>.</summary>
    public static string Identifier(this ISymbol symbol) => symbol is ITypeSymbol ? EscapeType(symbol.Name) : Escape(symbol.Name);

    /// <summary>
    ///     The name of a type in code, which also needs the <c>@</c> for a word that is a keyword in some places only, such as <c>@record</c> and
    ///     <c>@required</c>.
    /// </summary>
    public static string EscapeType(string name) => SyntaxFacts.GetContextualKeywordKind(name) == SyntaxKind.None ? Escape(name) : "@" + name;

    /// <summary>The name of a member, a parameter or a namespace in code.</summary>
    public static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;

    /// <summary>A namespace as a part of the name <c>GetTypeByMetadataName</c> finds a type by.</summary>
    public static string MetadataName(this INamespaceSymbol @namespace) => @namespace.ToDisplayString(MetadataFormat);
}
