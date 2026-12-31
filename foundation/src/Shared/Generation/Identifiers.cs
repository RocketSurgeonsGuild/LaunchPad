using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Rocket.Surgery.LaunchPad.Generation;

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

    /// <summary>A name with its first letter in lower case, as a parameter or a field has it. <c>URL</c> becomes <c>uRL</c>.</summary>
    public static string CamelCase(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];

    /// <summary>A name as <c>JsonNamingPolicy.CamelCase</c> writes it: <c>URL</c> becomes <c>url</c>, and <c>IOStream</c> <c>ioStream</c>.</summary>
    public static string JsonCamelCase(string name)
    {
        if (string.IsNullOrEmpty(name) || !char.IsUpper(name[0])) return name;
        var chars = name.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (i == 1 && !char.IsUpper(chars[i])) break;
            var hasNext = i + 1 < chars.Length;
            if (i > 0 && hasNext && !char.IsUpper(chars[i + 1]))
            {
                if (chars[i + 1] == ' ') chars[i] = char.ToLowerInvariant(chars[i]);
                break;
            }

            chars[i] = char.ToLowerInvariant(chars[i]);
        }

        return new(chars);
    }

    /// <summary>A namespace as a part of the name <c>GetTypeByMetadataName</c> finds a type by.</summary>
    public static string MetadataName(this INamespaceSymbol @namespace) => @namespace.ToDisplayString(MetadataFormat);

    /// <summary>The name <c>GetTypeByMetadataName</c> finds a type by.</summary>
    public static string MetadataName(this ITypeSymbol symbol)
    {
        var type = symbol is INamedTypeSymbol named ? named.OriginalDefinition : symbol;
        return type.ContainingType is { } containing
            ? containing.MetadataName() + "+" + type.MetadataName
            : type.ContainingNamespace is { IsGlobalNamespace: false } ns
                ? ns.MetadataName() + "." + type.MetadataName
                : type.MetadataName;
    }
}
