using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Analyzers;

/// <summary>
///     What a generated file has to import. A type that is found is named from the global namespace on and needs nothing; one that another generator
///     writes isn't there yet, so all there is of it is the name in the source, which has to be found from the generated file as well.
/// </summary>
internal static class FileImports
{
    /// <summary>Whether a type, or one in it, isn't there while the generator runs.</summary>
    public static bool HasUnknownType(ITypeSymbol type) => type switch
    {
        IErrorTypeSymbol => true,
        IArrayTypeSymbol array => HasUnknownType(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(HasUnknownType) || named.ContainingType is { } containing && HasUnknownType(containing),
        _ => false,
    };

    /// <summary>The directives with which the types of members are found in a file in the namespace of <paramref name="target" />, if one isn't there yet.</summary>
    /// <param name="compilation">The compilation.</param>
    /// <param name="target">The type the file is about.</param>
    /// <param name="members">The properties and parameters whose types the file names.</param>
    public static IEnumerable<string> OfUnknownTypes(Compilation compilation, INamedTypeSymbol target, IEnumerable<ISymbol> members)
    {
        ISymbol[] unknown = [.. members.Where(static z => z switch { IPropertySymbol property => HasUnknownType(property.Type), IParameterSymbol parameter => HasUnknownType(parameter.Type), _ => false })];
        return unknown
              .SelectMany(static z => z.DeclaringSyntaxReferences)
              .SelectMany(reference => Around(compilation, reference.GetSyntax()))
              .Concat(unknown.SelectMany(z => NamespacesOf(compilation, z.ContainingType, target)).Select(static space => "using " + space.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ";"))
              .Distinct(StringComparer.Ordinal);
    }

    /// <summary>The namespaces a type is in, innermost first, without those <paramref name="target" /> is in too, where they are found without a directive.</summary>
    public static IEnumerable<INamespaceSymbol> NamespacesOf(Compilation compilation, INamedTypeSymbol type, INamedTypeSymbol target)
    {
        var ofTarget = target.ContainingNamespace.ToDisplayString() + ".";
        for (var space = compilation.GetCompilationNamespace(type.ContainingNamespace); space is { IsGlobalNamespace: false }; space = space.ContainingNamespace)
        {
            if (ofTarget.StartsWith(space.ToDisplayString() + ".", StringComparison.Ordinal)) yield break;
            yield return space;
        }
    }

    /// <summary>What is imported where <paramref name="node" /> is, by its file and its namespaces.</summary>
    public static IEnumerable<string> Around(Compilation compilation, SyntaxNode node)
    {
        var directives = node
                        .Ancestors()
                        .SelectMany(
                             static ancestor => ancestor switch
                             {
                                 CompilationUnitSyntax file => file.Usings,
                                 BaseNamespaceDeclarationSyntax space => space.Usings,
                                 _ => default,
                             }
                         )
                        .Where(static directive => directive.GlobalKeyword.IsKind(SyntaxKind.None));
        foreach (var directive in directives)
        {
            var symbol = compilation.GetSemanticModel(directive.SyntaxTree).GetSymbolInfo(directive.NamespaceOrType).Symbol;
            // What isn't there yet is imported as it is written. An alias of what is there was replaced by it.
            if (symbol is null or IErrorTypeSymbol) yield return directive.WithoutTrivia().ToString();
            else if (directive.Alias is null) yield return ( directive.StaticKeyword.IsKind(SyntaxKind.None) ? "using " : "using static " ) + symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ";";
        }
    }
}
