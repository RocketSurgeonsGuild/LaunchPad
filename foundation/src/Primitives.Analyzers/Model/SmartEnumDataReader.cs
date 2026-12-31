using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Rocket.Surgery.LaunchPad.Primitives.Analyzers.Model;

/// <summary>Reads the data of a smart enum: what each of its members carries besides its value.</summary>
internal static class SmartEnumDataReader
{
    /// <summary>A value every member carries: a get-only auto-property or a readonly instance field without an initializer. Null for anything else.</summary>
    public static SmartEnumData? Read(ISymbol symbol, CancellationToken cancellationToken)
    {
        var type = symbol switch
        {
            IPropertySymbol { IsStatic: false, IsAbstract: false, IsVirtual: false, IsOverride: false, SetMethod: null } property
                when IsAutoProperty(property, cancellationToken) => property.Type,
            IFieldSymbol { IsStatic: false, IsReadOnly: true, IsConst: false, IsImplicitlyDeclared: false } field
                when SmartEnumSyntax.SingleSyntax(field, cancellationToken) is VariableDeclaratorSyntax { Initializer: null } => field.Type,
            _ => null,
        };
        return type is null
            ? null
            : new(symbol.Name, type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
                SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier | SymbolDisplayMiscellaneousOptions.UseSpecialTypes)));
    }

    public static ITypeSymbol DataType(ISymbol symbol) => symbol is IPropertySymbol property ? property.Type : ( (IFieldSymbol)symbol ).Type;

    /// <summary>
    ///     Whether a type is certainly less accessible than the internal constructor of a member's class (CS0051): when part of it is private,
    ///     declared in a type X, unless the smart enum is nested in X inside a private type, itself or one of its containing types strictly inside
    ///     X. The constructor is then seen only inside that private type, where the part is seen too; a protected or private protected smart enum
    ///     is seen by the types that derive from its container, which can't see the part. A protected or private protected part isn't reported:
    ///     whether it is visible enough depends on how the smart enum's containers derive from each other, and the compiler says so (CS0051).
    /// </summary>
    public static bool LessAccessibleThanInternal(ITypeSymbol type, INamedTypeSymbol smartEnum)
    {
        return Restricted(type).Any(part => !SeenWhereTheSmartEnumIs(part.ContainingType));

        bool SeenWhereTheSmartEnumIs(INamedTypeSymbol? declaredIn)
        {
            if (declaredIn is null) return false;
            var insidePrivate = false;
            foreach (var current in ContainingTypes.SelfAndAround(smartEnum))
            {
                if (SymbolEqualityComparer.Default.Equals(current, declaredIn)) return insidePrivate;
                if (current.DeclaredAccessibility == Accessibility.Private) insidePrivate = true;
            }

            return false;
        }

        static bool IsRestricted(INamedTypeSymbol type) => type.DeclaredAccessibility is Accessibility.Private;

        static IEnumerable<INamedTypeSymbol> Restricted(ITypeSymbol type)
        {
            switch (type)
            {
                case IArrayTypeSymbol array:
                    foreach (var part in Restricted(array.ElementType)) yield return part;
                    break;
                case IPointerTypeSymbol pointer:
                    foreach (var part in Restricted(pointer.PointedAtType)) yield return part;
                    break;
                case INamedTypeSymbol named:
                    foreach (var part in ContainingTypes.SelfAndAround(named).Where(IsRestricted)) yield return part;

                    foreach (var argument in named.TypeArguments)
                    {
                        foreach (var part in Restricted(argument)) yield return part;
                    }

                    break;
                default:
                    break;
            }
        }
    }

    // `{ get; }` with no body and no initializer: what the constructor assigns.
    private static bool IsAutoProperty(IPropertySymbol property, CancellationToken cancellationToken) =>
        SmartEnumSyntax.SingleSyntax(property, cancellationToken) is PropertyDeclarationSyntax
        {
            ExpressionBody: null, Initializer: null, AccessorList.Accessors: [{ Body: null, ExpressionBody: null }],
        };
}
