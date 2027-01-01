using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Rocket.Surgery.LaunchPad.Analyzers.Core;

/// <summary>What is <c>[Experimental]</c> in a type, which the compiler has an error for wherever a file names it.</summary>
internal static class ExperimentalTypes
{
    /// <summary>
    ///     The IDs of the compiler's errors for a server that names a type, its members and constructors: too many do no harm, as they are only turned
    ///     off in the generated file.
    /// </summary>
    /// <param name="type">The type.</param>
    public static IEnumerable<string> Of(ITypeSymbol type) =>
        Named(type)
           .Concat(SelfAndBases(type).SelectMany(static t => t.GetMembers()).SelectMany(OfMember))
           .Concat(type is INamedTypeSymbol named ? named.TypeArguments.SelectMany(Of) : []);

    private static IEnumerable<string> OfMember(ISymbol member) =>
        Ids(member).Concat(
            member switch
            {
                IPropertySymbol property => Named(property.Type),
                IFieldSymbol field => Named(field.Type),
                IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.Parameters.SelectMany(static p => Named(p.Type)),
                _ => [],
            }
        );

    private static IEnumerable<string> Named(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => Named(array.ElementType),
        INamedTypeSymbol named => ContainingTypes.SelfAndAround(named).SelectMany(static t => Ids(t).Concat(t.TypeArguments.SelectMany(Named))),
        _ => [],
    };

    private static IEnumerable<ITypeSymbol> SelfAndBases(ITypeSymbol type)
    {
        for (var current = type; current is { SpecialType: SpecialType.None }; current = current.BaseType) yield return current;
    }

    private static IEnumerable<string> Ids(ISymbol symbol) =>
        symbol.GetAttributes()
              .Where(static a => a.AttributeClass is { Name: "ExperimentalAttribute" } attribute && attribute.ToDisplayString() == "System.Diagnostics.CodeAnalysis.ExperimentalAttribute")
              .Select(static a => a.ConstructorArguments.FirstOrDefault().Value)
              .OfType<string>()
              .Where(SyntaxFacts.IsValidIdentifier);
}
