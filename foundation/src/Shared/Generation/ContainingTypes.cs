using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Generation;

/// <summary>The types a type is declared in, and what a generated part of it has to open to be a part of it.</summary>
internal static class ContainingTypes
{
    /// <summary>The types around a type, innermost first.</summary>
    public static IEnumerable<INamedTypeSymbol> Around(ISymbol symbol)
    {
        for (var current = symbol.ContainingType; current is { }; current = current.ContainingType) yield return current;
    }

    /// <summary>The type, then the types around it, innermost first.</summary>
    public static IEnumerable<INamedTypeSymbol> SelfAndAround(INamedTypeSymbol type)
    {
        yield return type;
        foreach (var containing in Around(type)) yield return containing;
    }

    /// <summary>
    ///     The type and the types around it that can't be completed, innermost first: none of their declarations says <c>partial</c>.
    /// </summary>
    public static IEnumerable<INamedTypeSymbol> NotPartial(INamedTypeSymbol type) => SelfAndAround(type).Where(static z => !IsPartial(z));

    /// <summary>Whether a declaration of the type in this compilation says <c>partial</c>.</summary>
    public static bool IsPartial(INamedTypeSymbol type) => Says(type, SyntaxKind.PartialKeyword);

    private static bool Says(INamedTypeSymbol type, SyntaxKind modifier)
    {
        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax() is TypeDeclarationSyntax declaration && declaration.Modifiers.Any(modifier)) return true;
        }

        return false;
    }

    /// <summary>The declarations to open around a part of the type, outermost first: <c>static partial class Launches&lt;T&gt;</c>.</summary>
    public static EquatableArray<string> Declarations(INamedTypeSymbol type) => new([.. Around(type).Reverse().Select(Declaration)]);

    /// <summary>
    ///     The declaration of a part of the type, with its kind, name and type parameters. Of its modifiers it has <c>static</c>, and
    ///     <c>unsafe</c> where a part says it, as that one counts for the part it is on only. Each of the others may be left out where another
    ///     part has it.
    /// </summary>
    public static string Declaration(INamedTypeSymbol type)
    {
        var keyword = type switch
        {
            { IsRecord: true, IsValueType: true } => "record struct",
            { IsRecord: true } => "record",
            { TypeKind: TypeKind.Struct } when type.DeclaringSyntaxReferences.Any(static z => z.GetSyntax() is UnionDeclarationSyntax) => "union",
            { TypeKind: TypeKind.Struct } => "struct",
            { TypeKind: TypeKind.Interface } => "interface",
            _ => "class",
        };
        return ( type.IsStatic ? "static " : "" ) + ( Says(type, SyntaxKind.UnsafeKeyword) ? "unsafe " : "" ) + "partial " + keyword + " " + SelfReference(type);
    }

    /// <summary>The type as its own code names it: with its type parameters, if it has any.</summary>
    public static string SelfReference(INamedTypeSymbol type) =>
        type.TypeParameters.IsEmpty ? type.Identifier() : type.Identifier() + "<" + string.Join(", ", type.TypeParameters.Select(static z => z.Identifier())) + ">";
}
